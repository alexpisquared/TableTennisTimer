const originalVolumes = new WeakMap();
let hasUserGesture = false;

document.addEventListener("pointerdown", () => { hasUserGesture = true; }, { capture: true, once: true });
document.addEventListener("keydown", () => { hasUserGesture = true; }, { capture: true, once: true });

window.PlayAudio = async (elementName, reduceVolume = false) => {
  const audio = document.getElementById(elementName);
  if (audio === null || !hasUserGesture) return;

  if (originalVolumes.has(audio)) {
    audio.volume = originalVolumes.get(audio);
    originalVolumes.delete(audio);
  }

  if (reduceVolume) {
    originalVolumes.set(audio, audio.volume);
    audio.volume *= 0.01;
  }

  try {
    await audio.play();
  } catch (error) {
    if (error?.name !== "NotAllowedError")
      console.warn("Audio playback failed:", error);
  }
}

window.PauseAudio = (elementName) => {
  const audio = document.getElementById(elementName);
  if (audio !== null) {
    audio.pause();
    if (originalVolumes.has(audio)) {
      audio.volume = originalVolumes.get(audio);
      originalVolumes.delete(audio);
    }
  }
}