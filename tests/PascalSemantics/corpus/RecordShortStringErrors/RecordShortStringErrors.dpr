program RecordShortStringErrors;

{ A record given to a short string, E2008 as dcc64 37.0 reports it, as for any value a short string does not take (TO-DO-PAS
  "Native Pascal: A Record Given to a Short String"): assigned, as a function's result, by Exit, as a value, const or
  constref argument, to a short string type of a name, to a string[5], to an element, a field, a property, through a
  pointer or a with statement; a record of operators, TGUID and an old-style object too; and in a bracketed list given to
  a dynamic array or an open array of short strings, with + too, as is any element a short string does not take, and an
  element of a set or a dynamic array named as the array's element is ('Set' and 'Set'). Written for these checks. }

{$APPTYPE CONSOLE}

type
  TRec = record X: Integer; end;
  TOpRec = record
    X: Integer;
    class operator Add(A, B: TOpRec): TOpRec;
  end;
  TS20 = string[20];
  TObj = object X: Integer; end;
  TCls = class
    FS: ShortString;
    property S: ShortString read FS write FS;
  end;
  THold = record SS: ShortString; end;
  TShorts = array of ShortString;
  TSets = array of set of Byte;
  TArrays = array of array of Integer;

class operator TOpRec.Add(A, B: TOpRec): TOpRec; begin Result.X := A.X + B.X; end;

procedure TakeShort(S: ShortString); begin end;
procedure TakeS20(S: TS20); begin end;
procedure TakeConstShort(const S: ShortString); begin end;
procedure TakeConstRefShort(const [ref] S: ShortString); begin end;
procedure TakeShorts(const A: array of ShortString); begin end;
procedure TakeShortArray(const A: TShorts); begin end;
procedure TakeIntegers(const A: array of Integer); begin end;
procedure TakeSets(const A: TSets); begin end;

function GetRec: TRec; begin end;

function AsResult: ShortString;
var
  R: TRec;
begin
  Result := R;
end;

function ByExit: ShortString;
var
  R: TRec;
begin
  Exit(R);
end;

const
  CR: TRec = (X: 1);

var
  R: TRec;
  OpR: TOpRec;
  O: TObj;
  G: TGUID;
  C: TCls;
  H: THold;
  PR: ^TRec;
  PS: ^ShortString;
  AR: array[0..1] of TRec;
  ASS: array[0..1] of ShortString;
  SS: ShortString;
  S20: TS20;
  S5: string[5];
  I: Integer;
  DS: TShorts;
  DI: array of Integer;
  DSets: TSets;
  CS: set of AnsiChar;
  DA: TArrays;
  A: array of Integer;
begin
  SS := R;
  SS := OpR;
  SS := O;
  SS := G;
  S20 := R;
  S5 := R;
  TakeShort(R);
  TakeS20(R);
  TakeConstShort(R);
  TakeConstRefShort(R);
  SS := GetRec;
  SS := CR;
  SS := AR[0];
  SS := PR^;
  ASS[0] := R;
  H.SS := R;
  C.S := R;
  C.FS := R;
  PS^ := R;
  with H do SS := R;
  DS := [R];
  DS := [I];
  DS := ['a', R];
  DS := [I, R];
  DS := [I,
    R];
  DS := DS + [R];
  DS := [I] + DS;
  TakeShorts([R]);
  TakeShorts([I, R]);
  TakeShorts([
    R]);
  TakeShortArray([R]);
  TakeShorts(R);
  DI := [R, R];
  TakeIntegers([R]);
  DSets := [CS];
  DSets := DSets + [CS];
  TakeSets([CS]);
  DA := [A];
end.
