program ReferenceResultsCompared;
{ A function's result of a reference to type compared with nil and with another such result, as dcc64 37.0 compiles it
  (TO-DO-PAS "Native Pascal: A Reference-to Function's Result Compared"): the function called, its result not, and the
  references compared by identity: GetR = nil, GetR <> nil, nil = GetR, GetR = GetR (both called, left first, one
  reference held twice equal, two anonymous methods made unequal), GetR() = nil, a reference to a function's result,
  a method's and a class method's (named through an object and through the class), in a condition, an assignment and
  beside or. }
type
  TRef0 = reference to procedure;
  TRefF0 = reference to function: Integer;
  TFoo = class
    function MGetR: TRef0;
    class function CGetR: TRef0;
  end;

var
  Held: TRef0;
  HeldF: TRefF0;
  Calls: Integer;
  B: Boolean;
  O: TFoo;

function GetR: TRef0;
begin
  Inc(Calls);
  WriteLn('GetR ', Calls);
  Result := Held;
end;

function GetRF: TRefF0;
begin
  WriteLn('GetRF');
  Result := HeldF;
end;

function NewR: TRef0;
begin
  WriteLn('NewR');
  Result := procedure begin WriteLn('new called') end;
end;

function TFoo.MGetR: TRef0;
begin
  WriteLn('MGetR');
  Result := Held;
end;

class function TFoo.CGetR: TRef0;
begin
  WriteLn('CGetR');
  Result := Held;
end;

begin
  WriteLn(GetR = nil);
  WriteLn(GetR <> nil);
  WriteLn(nil = GetR);
  WriteLn(GetR = GetR);
  Held := procedure begin WriteLn('Held called') end;
  WriteLn(GetR = nil);
  WriteLn(GetR <> nil);
  WriteLn(nil <> GetR);
  WriteLn(GetR = GetR);
  WriteLn(GetR <> GetR);
  WriteLn(NewR = NewR);
  WriteLn(NewR <> nil);
  WriteLn(GetRF = nil);
  HeldF := function: Integer begin WriteLn('HeldF called'); Result := 3 end;
  WriteLn(GetRF = nil);
  WriteLn(GetRF = GetRF);
  WriteLn(GetR() = nil);
  WriteLn(GetR() = GetR());
  B := GetR = nil;
  WriteLn(B);
  if GetR <> nil then WriteLn('assigned');
  if (GetR = nil) or (GetRF <> nil) then WriteLn('either');
  O := TFoo.Create;
  WriteLn(O.MGetR = nil, ' ', O.MGetR = GetR);
  WriteLn(TFoo.CGetR <> nil, ' ', O.CGetR = O.MGetR);
  O.Free;
  Held := nil;
  WriteLn(GetR = nil, ' ', Calls);
end.

(* Output:
GetR 1
TRUE
GetR 2
FALSE
GetR 3
TRUE
GetR 4
GetR 5
TRUE
GetR 6
FALSE
GetR 7
TRUE
GetR 8
TRUE
GetR 9
GetR 10
TRUE
GetR 11
GetR 12
FALSE
NewR
NewR
FALSE
NewR
TRUE
GetRF
TRUE
GetRF
FALSE
GetRF
GetRF
TRUE
GetR 13
FALSE
GetR 14
GetR 15
TRUE
GetR 16
FALSE
GetR 17
assigned
GetR 18
GetRF
either
MGetR
FALSE MGetR
GetR 19
TRUE
CGetR
TRUE CGetR
MGetR
TRUE
GetR 20
TRUE 20
*)
