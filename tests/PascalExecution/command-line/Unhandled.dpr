program Unhandled;

{ An exception that nothing handles, raised by a routine (with no argument) or by a division by zero (divide), two calls
  below the main block: Delphi's line on the standard output, the frames on the standard error (TO-DO-PAS "npas: -g and
  the Unhandled Exception's Frames"). Its lines are those PascalExecution's checks name: keep them where they are. }

uses
  System.SysUtils;

type
  EConfig = class(Exception);

var
  Count: Integer;

function Divide(A, B: Integer): Integer;
begin
  Result := A div B;
end;

procedure Load(const Name: string);
var
  Size: Integer;
begin
  Size := Length(Name);
  if ParamStr(1) = 'divide' then
    Count := Divide(Size, Count)
  else
    raise EConfig.Create('No settings file ' + Name);
end;

procedure Start;
begin
  Count := 0;
  Load('app.ini');
end;

begin
  WriteLn('starting');
  Start;
end.
