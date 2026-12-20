namespace TableTennisTimer.Models;

public class ModelCourt
{
  const int _min = 50;
int  _lessMilliSec = 94_000;

  int _ms = 200, _a;
  object? wakeLock_OLD;
  DateTimeOffset _nextTime = DateTimeOffset.Now;
  public string CountdownString = "";
  string lowerLog = "";
  public string WLStatus = "WLStatus";
  public string ErrorMsg = "";
  public double Progress = 50, Regress = 50, version = 20240722.2200;

  public IWebEventLoggerService? WebEventLoggerService { get; set; }
  public IJSRuntime? JSRuntime { get; set; }
  public WebEventLog? WebEventLog { get; set; }

#if DEBUG
  const bool isDebug = true;
#else
  const bool isDebug = false;
#endif

  double _selectPeriodInMin; public double SelectPeriodInMin
  {
    get => _selectPeriodInMin;
    set { _selectPeriodInMin = value; IsSelected = true; SetNextTimesString(); }
  }
  double _countdownDurationInMin = 10;
  bool _firstCountdownPending = true;
  bool _isRoundedMode = true; public bool IsRoundedMode { get => _isRoundedMode; set { _isRoundedMode = value; SetNextTimesString(); } }

  void SetNextTimesString()
  {
    _nextTime = CalculateNextTime(IsRoundedMode);
    NextTime_String = $"{_nextTime:HH:mm:ss}";
  }

  async Task StartAgain()
  {
    IsRoundedMode = false;
    _countdownDurationInMin = _selectPeriodInMin;
    _firstCountdownPending = true;
    Initiated = IsSelected = true;
    await PlayResource("Intro");
    SetWakeLockOn.Invoke();
    await PlayResource("LastM", 10); // preload!!!
    await PlayResource("Rotat", 10); // preload!!!
    //tmi: _ = Task.Run(async () => await LogToAzureLog($"ttt·Start-{(_isRoundedMode ? "Round" : "Dirty")}")); // :too slow, thus: Fire and forget.
    if (IsLooping != true)
      await MainLoopTask();
  }

  public async void Start10Async() => await StartAgain();
  public async void Start08Async() => await StartAgain();
  public async void Start09Async() => await StartAgain();
  public async void StopButton()
  {
    IsLooping = false;
    CountdownString = "Stop"; await Task.Delay(333);
    Initiated = IsSelected = false;
    SetWakeLockOff.Invoke();
    _ = Task.Run(async () => await LogToAzureLog($"ttt·Stop-{(_isRoundedMode ? "Round" : "Dirty")}")); // :too slow, thus: Fire and forget.
  }

  public List<PlayPeriod> PlayPeriods { get; set; } = [new(10), new(15)];
  public string SelectedTimeString => $"{_selectPeriodInMin,4:N1} min";

  [Parameter] public bool Initiated { get; set; } = false;
  [Parameter] public bool IsSelected { get; set; } = false;
  [Parameter] public bool IsLooping { get; set; }
  public bool IsAudible { get; set; } = true;
  public bool IsDebug { get; set; } = isDebug;
  public string NextTime_String { get; private set; } = "";
  public string LowerLog { get => lowerLog; set => lowerLog += $"\n{value}"; }

  public void StopTimer() => IsLooping = false;
  public ModelCourt(Action stateHasChanged, Action setWakeLockOn, Action setWakeLockOff)
  {
    StateHasChanged = stateHasChanged;
    SetWakeLockOn = setWakeLockOn;
    SetWakeLockOff = setWakeLockOff;
    //IsAudible = true; // !IsDebug;
  }
  public async Task OnInitializedAsync()
  {
    SelectPeriodInMin = 8.5;
    _lessMilliSec = 0;
  }

  readonly Action SetWakeLockOn;
  readonly Action SetWakeLockOff;
  readonly Action StateHasChanged;

  public void CheckboxChanged(bool e) => LowerLog = $"Audio is {((IsAudible = e) ? "ON" : "Off")}.";

  public async Task MainLoopTask()
  {
    IsLooping = true;
    IsRoundedMode = false;

    _nextTime = CalculateNextTime(IsRoundedMode, _lessMilliSec, _countdownDurationInMin);
    NextTime_String = $"{_nextTime:HH:mm:ss}";
    Task rotationTask = Task.CompletedTask;

    while (IsLooping)
    {
      var now = DateTimeOffset.Now;

      while (IsLooping && now < _nextTime)
      {
        var prev = _countdownDurationInMin;
        await Task.Delay(991);
        if (rotationTask.IsCompleted)
          await rotationTask;
        if (prev != _countdownDurationInMin)
        {
          _nextTime = CalculateNextTime(IsRoundedMode, 0, _countdownDurationInMin);
          NextTime_String = $"{_nextTime:HH:mm:ss}";
        }

        now = DateTimeOffset.Now;
        var secondsLeft = (_nextTime - now).TotalSeconds;
        CountdownString = $"{_nextTime - now:m\\:ss}";
        var durationSeconds = _countdownDurationInMin * 60;
        Progress = durationSeconds == 0 ? 100 : 100 * (durationSeconds - secondsLeft) / durationSeconds;
        Regress = 100 - Progress;

        StateHasChanged(); // await InvokeAsync(StateHasChanged);

        if (secondsLeft is >= 59 and <= 61)
        {
          await PlayWavFilesAsync("LastM", 1410, "cheerfulLastMinute");
          await Task.Delay(1_640);
        }
        //else  if (((int)secondsLeft + 11) % 20 == 0) // workaround for PWA mode, where the screen lock is not available.
        //  {
        //    _ms = _ms > _min ? _ms - 50 : _min;
        //    await PlayResource(_audios[_a++ % _audios.Length], _ms, reduceVolume: true);
        //  }

      } // while (now < _nextTime)

      if (_firstCountdownPending)
      {
        _firstCountdownPending = false;
        _countdownDurationInMin = 10;
      }

      _nextTime = CalculateNextTime(IsRoundedMode, 0, _countdownDurationInMin);

      NextTime_String = isDebug ? $"{NextTime_String}\n{_nextTime:HH:mm:ss.fff}" : $"{_nextTime:HH:mm:ss}";

      Debug.WriteLine($"{DateTime.Now:HH:mm:ss.fff}  {_nextTime:HH:mm:ss.fff}");

      if (IsLooping)
      {
        await rotationTask;
        CountdownString = "Rotate";
        StateHasChanged(); // await InvokeAsync(StateHasChanged);
        rotationTask = PlayRotationAsync();
      }
      else
      {
        CountdownString = "Start";
        ErrorMsg = "·";
      }
    } // while (IsLooping)

    await rotationTask;
    await Task.Delay(250); // collides with the "Wake Lock released" sound. ...on NG.

    await PlayResource("Chirp", 500);
  }

  async Task PlayRotationAsync()
  {
    await PlayWavFilesAsync("Rotat", 5_590, "cheerfulRotate");
    await LogToAzureLog($"ttt·Rotation v{version}");
  }

  private async Task LogToAzureLog(string dd)
  {
    ArgumentNullException.ThrowIfNull(WebEventLog, "@26");
    WebEventLog.EventName = dd;
    WebEventLog.DoneAt = DateTime.Now;

    ArgumentNullException.ThrowIfNull(WebEventLoggerService, "@22");
    LowerLog = await WebEventLoggerService.LogEventAsync(/*"memberSince",*/ WebEventLog);
  }

  DateTimeOffset CalculateNextTime(bool isRounded, int lessMiliSeconds = 0, double? durationInMin = null)
  {
    var duration = durationInMin ?? _selectPeriodInMin;
    var now = DateTimeOffset.Now;
    if (duration <= 0)
      return now;

    return isRounded ?
      now.AddMinutes(duration - (now.Minute % duration)).AddSeconds(-now.Second).AddMilliseconds(-now.Millisecond) :
      now.AddMinutes(duration).AddMilliseconds(-200 - lessMiliSeconds);
  }

  public async void HardRefresh()
  {
    // perform hard refresh by reloading the page, which will reload the entire app from the server, thus resetting all states and timers. 
    ArgumentNullException.ThrowIfNull(JSRuntime, "@23");
    await JSRuntime.InvokeVoidAsync("location.reload");
  }
  public async void PlayIntro() => await PlayWavFilesAsync("Intro", 360);
  public async void PlayLastM() => await PlayWavFilesAsync("LastM", 0_500);
  public async void PlayRotat() => await PlayWavFilesAsync("Rotat", 4_500);
  public async void PlayChirp() => await PlayWavFilesAsync("Chirp", 0_500);

  readonly string[] _audios = { "Intro", "LastM", "Rotat", "cheerfulLastMinute", "cheerfulRotate", "LockReleased", "Chirp" }; /*"IntrQ", "LastQ", "RotaQ", "ChirQ", "angryLastMinute", "calmLastMinute", "gentleLastMinute", "sadLastMinute", "seriousLastMinute", "angryRotate", "calmRotate", "cheerfulRotate", "gentleRotate", "sadRotate", "seriousRotate",  */

  public async void PlayAllMs()
  {
    try
    {
      foreach (var item in _audios) await PlayResource(item, 800);      //tmi: LowerLog = $"{DateTime.Now:HH:mm:ss}  played _audios ■ ■ ■";
    }
    catch (Exception err) { ErrorMsg = $"{err.GetType().Name}.{nameof(RequestWakeLock_nogoOnIPhone)}, {err.Message}"; WriteLine(ErrorMsg); }
  }

  async Task PlayWavFilesAsync(string name, int delay, string? speech = null)
  {
    await PlayResource(name);
    await Task.Delay(delay); // will not play speech if delay is too short.
    if (speech is not null)
      await PlayResource(speech);
  }
  public async Task PlayResource(string filePath, int pauseAtMs = 0, bool reduceVolume = false)
  {
    try
    {
      if (IsAudible)
      {
        ArgumentNullException.ThrowIfNull(JSRuntime, "@21");

        _ = await JSRuntime.InvokeAsync<Task>("PlayAudio", filePath, reduceVolume);

        LowerLog = $"{DateTime.Now:HH:mm:ss} {pauseAtMs,5} ms  of {filePath}";

        if (pauseAtMs == 0) return;

        await Task.Delay(pauseAtMs);
        _ = await JSRuntime.InvokeAsync<Task>("PauseAudio", filePath);
      }
      else
      {
        LowerLog = $"{filePath} ...but Audio is off.";
      }
    }
    catch (Exception err) { ErrorMsg = $"{err.GetType().Name}.{nameof(RequestWakeLock_nogoOnIPhone)}, {err.Message}"; WriteLine(ErrorMsg); }
  }

  async Task RequestWakeLock_nogoOnIPhone()
  {
    try
    {
      ArgumentNullException.ThrowIfNull(JSRuntime, "@20");
      wakeLock_OLD = await JSRuntime.InvokeAsync<object>("navigator.wakeLock.request", "screen"); //todo: if nogo: https://dev.to/this-is-learning/how-to-prevent-the-screen-turn-off-after-nxt-while-in-blazor-4b29
      WLStatus = "Wake Lock is  active -- !";
    }
    catch (Exception err) { ErrorMsg = $"{err.GetType().Name}.{nameof(RequestWakeLock_nogoOnIPhone)}, {err.Message}"; WriteLine(ErrorMsg); }
  }
}
///todo: remove logging of navigations to home page in favour of actual manipulations:
/// - period, timer selection
/// - actual goes offs
