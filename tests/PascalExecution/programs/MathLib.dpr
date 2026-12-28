library MathLib;
{ A Native Pascal library (TO-DO-PAS "Native Pascal: Libraries"), which LibraryUser loads by external and LibraryLoader by
  LoadLibrary: routines exported by their names, by a name of their own and by index, a PChar both ways, var parameters,
  a Boolean; its unit's initialization and its block when it is loaded, DllProc and its unit's finalization when it is
  unloaded; IsLibrary and HInstance. }
uses
  SysUtils, MathLibLog;

var
  Calls: Integer;

function Add(A, B: Integer): Integer;
begin
  Inc(Calls);
  Result := A + B;
end;

function Twice(X: Double): Double;
begin
  Inc(Calls);
  Result := X * 2;
end;

{ The greeting's length, and the greeting copied to Buffer where it has room for it. }
function Greet(Name, Buffer: PChar; Size: Integer): Integer;
var
  Text: string;
begin
  Inc(Calls);
  Text := 'Hello, ' + string(Name) + '!';
  if Length(Text) < Size then
    StrPCopy(Buffer, Text);
  Result := Length(Text);
end;

procedure Swap(var A, B: Integer);
var
  T: Integer;
begin
  Inc(Calls);
  T := A;
  A := B;
  B := T;
end;

function CallCount: Integer;
begin
  Result := Calls;
end;

function IsOdd(N: Integer): Boolean;
begin
  Result := Odd(N);
end;

function Instance: HINST;
begin
  Result := HInstance;
end;

{ Windows' notifications: a thread's start and end, which there are none of here, and the unloading. }
procedure Notify(Reason: Integer);
begin
  if Reason = 0 then
    Log('unloading');
end;

exports
  Add,
  Twice name 'Double',
  Greet,
  Swap,
  CallCount index 7,
  IsOdd name 'IsOddNumber' index 8,
  Instance;

begin
  WriteLn('MathLib: loaded, IsLibrary ', IsLibrary, ', HInstance set ', HInstance <> 0);
  DllProc := Notify;
end.
