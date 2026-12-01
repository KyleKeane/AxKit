# axKit speech capture (docs/axKit/automation.md, tier 3): what NVDA speaks, when it cancels speech, and every focus it
# takes (the name, and whether the object holds the focused state; a "focus" line, not speech), written to
# %TEMP%\axkit-nvda-speech.log, one line each with the time, only while %TEMP%\axkit-nvda-capture.on exists, which the
# test runner makes for its run and removes after it. Nothing the user hears in daily use is recorded.

import os
import time

import controlTypes
import globalPluginHandler
import speech
from speech import extensions

FLAG = os.path.join(os.environ.get("TEMP", "."), "axkit-nvda-capture.on")
LOG = os.path.join(os.environ.get("TEMP", "."), "axkit-nvda-speech.log")


# A run of every script takes under an hour. A flag older than this was left by a run that ended without its end (the
# runner killed): it is not obeyed, so that nothing of daily use is ever recorded (docs/axKit/repairs.json R-33).
FLAG_MAX_AGE_SECONDS = 2 * 60 * 60


def _capturing():
	try:
		return time.time() - os.path.getmtime(FLAG) < FLAG_MAX_AGE_SECONDS
	except OSError:
		return False


def _write(kind, text):
	if not _capturing():
		return
	try:
		with open(LOG, "a", encoding="utf-8") as log:
			log.write("%.3f\t%s\t%s\n" % (time.time(), kind, text.replace("\n", " ")))
	except OSError:
		pass


def _onSpeech(speechSequence=None, *args, **kwargs):
	text = " ".join(item for item in (speechSequence or []) if isinstance(item, str)).strip()
	if text:
		_write("speak", text)


def _onCancel(*args, **kwargs):
	_write("cancel", "")


class GlobalPlugin(globalPluginHandler.GlobalPlugin):

	def __init__(self):
		super().__init__()
		self._original = None
		if hasattr(extensions, "pre_speech"):
			extensions.pre_speech.register(_onSpeech)
		else:
			# Before the extension point: the speak function wrapped.
			self._original = speech.speech.speak

			def speak(speechSequence, *args, **kwargs):
				_onSpeech(speechSequence)
				return self._original(speechSequence, *args, **kwargs)

			speech.speech.speak = speak
			speech.speak = speak
		if hasattr(extensions, "speechCanceled"):
			extensions.speechCanceled.register(_onCancel)

	def event_gainFocus(self, obj, nextHandler):
		# Every focus NVDA takes, with the name and whether the object holds the focused state, so that a pass shows what
		# NVDA got after a burst of arrows (docs/axKit/SPEC.md AX-7.14): a "focus" line, which the runner does not take
		# for speech. Written before NVDA's own handling, which speaks it.
		try:
			focused = controlTypes.State.FOCUSED in obj.states
			_write("focus", "%s\tfocused=%s" % (obj.name or "", "yes" if focused else "no"))
		except Exception:
			pass
		nextHandler()

	def terminate(self):
		if hasattr(extensions, "pre_speech"):
			extensions.pre_speech.unregister(_onSpeech)
		elif self._original is not None:
			speech.speech.speak = self._original
			speech.speak = self._original
		if hasattr(extensions, "speechCanceled"):
			extensions.speechCanceled.unregister(_onCancel)
		super().terminate()
