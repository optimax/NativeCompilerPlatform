program WindowsDeviceScaleFactor;

{$APPTYPE CONSOLE}

{ Winapi.ShlObj's DEVICE_SCALE_FACTOR as Delphi's unit declares it (TO-DO-PAS "Native Pascal: TCharHelper's Class
  Functions of a String and a UCS4Char, and Winapi.ShlObj's DEVICE_SCALE_FACTOR, as Delphi's"), where Microsoft's
  metadata gives an integer with constants: an enumeration of four bytes from DEVICE_SCALE_FACTOR_INVALID (0) to
  SCALE_500_PERCENT (500), its members named alone and by its type, TDeviceScaleFactor its alias; Inc, Succ, comparisons,
  a value cast to it, a case statement of its members, and GetScaleFactorForMonitor's out parameter of it on the primary
  monitor. The output is dcc64's. }

uses
  Winapi.Windows, Winapi.ShlObj, Winapi.ShellScaling, Winapi.MultiMon, System.SysUtils;

var
  D: DEVICE_SCALE_FACTOR;
  T: TDeviceScaleFactor;
  H: HMONITOR;
  R: HRESULT;
  P: TPoint;

begin
  WriteLn('SizeOf ', SizeOf(DEVICE_SCALE_FACTOR), ' Low ', Ord(Low(DEVICE_SCALE_FACTOR)), ' High ', Ord(High(DEVICE_SCALE_FACTOR)));
  WriteLn(Ord(DEVICE_SCALE_FACTOR_INVALID), ' ', Ord(SCALE_100_PERCENT), ' ', Ord(SCALE_120_PERCENT), ' ',
    Ord(SCALE_125_PERCENT), ' ', Ord(SCALE_140_PERCENT), ' ', Ord(SCALE_150_PERCENT), ' ', Ord(SCALE_160_PERCENT), ' ',
    Ord(SCALE_175_PERCENT), ' ', Ord(SCALE_180_PERCENT), ' ', Ord(SCALE_200_PERCENT), ' ', Ord(SCALE_225_PERCENT), ' ',
    Ord(SCALE_250_PERCENT), ' ', Ord(SCALE_300_PERCENT), ' ', Ord(SCALE_350_PERCENT), ' ', Ord(SCALE_400_PERCENT), ' ',
    Ord(SCALE_450_PERCENT), ' ', Ord(SCALE_500_PERCENT));
  WriteLn(Ord(DEVICE_SCALE_FACTOR.SCALE_500_PERCENT), ' ', Ord(DEVICE_SCALE_FACTOR.DEVICE_SCALE_FACTOR_INVALID), ' ',
    Ord(TDeviceScaleFactor.SCALE_175_PERCENT), ' ', SizeOf(TDeviceScaleFactor));
  D := SCALE_150_PERCENT;
  Inc(D);
  WriteLn(Ord(D), ' ', D = SCALE_150_PERCENT, ' ', D > SCALE_150_PERCENT, ' ', Ord(Succ(SCALE_100_PERCENT)));
  D := DEVICE_SCALE_FACTOR(225);
  T := D;
  WriteLn(D = SCALE_225_PERCENT, ' ', T = TDeviceScaleFactor.SCALE_225_PERCENT);
  case T of
    SCALE_100_PERCENT: WriteLn('100');
    SCALE_225_PERCENT: WriteLn('225');
  else
    WriteLn('other');
  end;
  P.X := 0;
  P.Y := 0;
  H := MonitorFromPoint(P, MONITOR_DEFAULTTOPRIMARY);
  R := GetScaleFactorForMonitor(H, T);
  WriteLn(R, ' ', (Ord(T) >= 100) and (Ord(T) <= 500));
end.

(* Output:
SizeOf 4 Low 0 High 500
0 100 120 125 140 150 160 175 180 200 225 250 300 350 400 450 500
500 0 175 4
151 FALSE TRUE 101
TRUE TRUE
225
0 TRUE
*)
