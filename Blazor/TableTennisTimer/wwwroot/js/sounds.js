const originalVolumes = new WeakMap();

window.PlayAudio = (elementName, reduceVolume = false) => {
  var audio = document.getElementById(elementName);
  if (audio !== null && audio != null) {
    if (originalVolumes.has(audio)) {
      audio.volume = originalVolumes.get(audio);
      originalVolumes.delete(audio);
    }
    if (reduceVolume) {
      originalVolumes.set(audio, audio.volume);
      audio.volume *= 0.1;
    }
    audio.play();
  }
}

window.PauseAudio = (elementName) => {
  var audio = document.getElementById(elementName);
  if (audio !== null && audio != null) {
    audio.pause();
    if (originalVolumes.has(audio)) {
      audio.volume = originalVolumes.get(audio);
      originalVolumes.delete(audio);
    }
  }
}