program ShortStringRoutineTypecast;

{ A routine's name not called cast to a short string type, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2089 for
  a Typecast of a Function's Short String Result, as dcc64", its probes), each on dcc64's line: the routine itself, no
  value of its result, E2089 (a function's short string result to a shorter, a longer and its own type, ShortString
  too, a method's, a class method's through its class, a name qualified by its program's, one a with statement finds,
  an Int64 result to a type of its size); a call with parentheses, a name in parentheses, a property and an expression
  cast; a procedural variable the variable seen as the string, E2089 where the sizes differ; a cast to string and to
  AnsiString a call. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TS5 = string[5];
  TS7 = string[7];
  TS10 = string[10];
  TC = class
    function GetP: TS5;
    property P: TS5 read GetP;
    function M: ShortString;
    class function CM: ShortString;
  end;
  TF = function: ShortString;
  TFI = function: Integer;

var
  S5: TS5;
  S7: TS7;
  S10: TS10;
  SS: ShortString;
  S: string;
  A: AnsiString;
  C: TC;
  F: TF;
  FI: TFI;

function GetSS: ShortString;
begin
  Result := 'abcdefgh';
end;

function Get5: TS5;
begin
  Result := 'abc';
end;

function GetI64: Int64;
begin
  Result := 1;
end;

function TC.GetP: TS5;
begin
  Result := 'p';
end;

function TC.M: ShortString;
begin
  Result := 'm';
end;

class function TC.CM: ShortString;
begin
  Result := 'c';
end;

procedure ToShorter;
begin
  S5 := TS5(GetSS);
end;

procedure ToItsOwn;
begin
  S5 := TS5(Get5);
end;

procedure ToLonger;
begin
  S10 := TS10(Get5);
end;

procedure ToShortString;
begin
  SS := ShortString(GetSS);
end;

procedure ShortStringOfShorter;
begin
  SS := ShortString(Get5);
end;

procedure AsArgument;
begin
  WriteLn(TS5(GetSS));
end;

procedure MethodName;
begin
  S5 := TS5(C.M);
end;

procedure ClassMethodName;
begin
  S5 := TS5(TC.CM);
end;

procedure QualifiedName;
begin
  S5 := TS5(ShortStringRoutineTypecast.GetSS);
end;

procedure WithName;
begin
  with C do
    S5 := TS5(M);
end;

procedure SameSizeResult;
begin
  S7 := TS7(GetI64);
end;

procedure ProceduralSizeDiffers;
begin
  S5 := TS5(F);
end;

procedure Taken;
begin
  S5 := TS5(GetSS());
  S5 := TS5(C.M());
  S5 := TS5(F());
  S5 := TS5((GetSS));
  S5 := TS5(C.P);
  S5 := TS5(GetSS + 'a');
  S7 := TS7(GetI64());
  S7 := TS7(F);
  S7 := TS7(FI);
  S := string(GetSS);
  A := AnsiString(GetSS);
end;

begin
  S5 := TS5(GetSS);
  S5 := TS5(Get5());
end.
