unit MathLibLog;
{ MathLib's log (TO-DO-PAS "Native Pascal: Libraries"): its lines counted, its initialization and finalization written. }
interface

procedure Log(const Text: string);

implementation

uses
  SysUtils;

var
  Lines: Integer;

procedure Log(const Text: string);
begin
  Inc(Lines);
  WriteLn('MathLib: ', Text);
end;

initialization
  Log('initialization');
finalization
  Log('finalization after ' + IntToStr(Lines) + ' lines');
end.
