program StringRefCounts;
{ System's StringRefCount, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: System's StringRefCount"): 0 for '', -1
  for a constant's string, else the number of references that hold it, of a string, a byte string (AnsiString,
  UTF8String, RawByteString) and a WideString, through its two overloads (UnicodeString and RawByteString, each a const
  parameter) and through procedural values of them. The counts where dcc64 holds a string (TO-DO-PAS "Native Pascal:
  String Reference Counts Where Section 16, Item 155 Lists Them, as dcc64"): a value parameter the routine names held
  while it runs, one it never names not, its argument not held by the caller, a const parameter's not at all; a call's
  result kept until the routine's end where it is not given to a local variable, a discarded one until its block's end;
  a byte string constant's string the constant's own, -1, shared by a local variable, a constant copied into a global, a
  class's field, a dynamic array's element, Result and Exit's value; UniqueString of a byte string. The output is dcc64
  37.0's, at -O0 and -O2. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  TOfUnicode = function(const S: UnicodeString): Longint;
  TOfBytes = function(const S: RawByteString): Longint;
  TRec = record
    S: string;
    A: AnsiString;
  end;
  PRec = ^TRec;
  TObj = class
    F: string;
    FA: AnsiString;
    procedure Named(S: string);
    procedure Unnamed(S: string);
  end;

const
  TypedA: AnsiString = 'typed';
  TypedS: string = 'typed';

var
  G, Seen: string;
  GA: AnsiString;
  GO: TObj;
  GL: TArray<string>;

function MakeS(const T: string): string;
begin
  Result := T + '!';
end;

function MakeA(const T: AnsiString): AnsiString;
begin
  Result := T + '!';
end;

function CountOf(const S: string): Integer;
begin
  Result := StringRefCount(S);
end;

{ G's count less the one that Seen adds to see it. }
function GlobalCount: Integer;
begin
  Seen := G;
  Result := StringRefCount(Seen) - 1;
  Seen := '';
end;

procedure Strings;
var
  S, T: string;
  L: TArray<string>;
begin
  Writeln('Strings');
  Writeln(' empty ', StringRefCount(S));
  S := 'abc';
  Writeln(' a constant''s ', StringRefCount(S));
  Writeln(' a constant ', StringRefCount('abc'));
  Writeln(' a character ', StringRefCount('c'));
  S := MakeS('abc');
  Writeln(' made ', StringRefCount(S));
  T := S;
  Writeln(' shared ', StringRefCount(S), ' ', StringRefCount(T));
  SetLength(L, 2);
  L[0] := S;
  L[1] := S;
  Writeln(' in an array too ', StringRefCount(S));
  L := nil;
  T := '';
  Writeln(' let go ', StringRefCount(S));
  Writeln(' a call''s result ', StringRefCount(MakeS('q')));
  Writeln(' a join ', StringRefCount(S + S));
  Writeln(' through a const parameter ', CountOf(S));
  UniqueString(S);
  Writeln(' unique ', StringRefCount(S));
end;

procedure ByteStrings;
var
  A, B: AnsiString;
  U: UTF8String;
  R: RawByteString;
begin
  Writeln('Byte strings');
  Writeln(' empty ', StringRefCount(A));
  A := MakeA('abc');
  Writeln(' made ', StringRefCount(A));
  B := A;
  Writeln(' shared ', StringRefCount(A));
  R := A;
  Writeln(' a RawByteString too ', StringRefCount(R));
  B := '';
  R := '';
  Writeln(' let go ', StringRefCount(A));
  U := UTF8String(MakeS('u'));
  Writeln(' a UTF8String ', StringRefCount(U));
  Writeln(' a call''s result ', StringRefCount(MakeA('q')));
end;

procedure Others;
var
  S: string;
  A: AnsiString;
  W: WideString;
  F1: TOfUnicode;
  F2: TOfBytes;
begin
  Writeln('Others');
  W := MakeS('w');
  Writeln(' a WideString ', StringRefCount(W));
  S := MakeS('f');
  A := MakeA('f');
  F1 := StringRefCount;
  F2 := StringRefCount;
  Writeln(' through procedural values ', F1(S), ' ', F2(A), ' ', F1(''), ' ', F1('x'));
end;

procedure Named(S: string);
begin
  Writeln('  named ', StringRefCount(S));
end;

procedure NamedA(A: AnsiString);
begin
  Writeln('  named byte string ', StringRefCount(A));
end;

procedure NamedR(R: RawByteString);
begin
  Writeln('  named RawByteString ', StringRefCount(R));
end;

procedure Unnamed(S: string);
begin
  Writeln('  unnamed, G ', GlobalCount);
end;

procedure NamedG(S: string);
begin
  if S = 'none' then
    Writeln;
  Writeln('  named, G ', GlobalCount);
end;

procedure Written(S: string);
begin
  Writeln('  written, before ', StringRefCount(S));
  S := S + 'x';
  Writeln('  written, after ', StringRefCount(S));
end;

procedure Nested(S: string);

  procedure Inner;
  begin
    Writeln('  read by a nested routine ', StringRefCount(S));
  end;

begin
  Inner;
end;

procedure TObj.Named(S: string);
begin
  Writeln('  a method''s named ', StringRefCount(S));
end;

procedure TObj.Unnamed(S: string);
begin
  Writeln('  a method''s unnamed, G ', GlobalCount);
end;

procedure ConstG(const S: string);
begin
  Writeln('  const ', StringRefCount(S));
end;

procedure ValueParameters;
var
  S: string;
  A: AnsiString;
begin
  Writeln('Value parameters');
  S := MakeS('v');
  Named(S);
  Writeln(' after ', StringRefCount(S));
  Written(S);
  Writeln(' after written ', StringRefCount(S));
  Nested(S);
  GO.Named(S);
  Named('constant');
  Named(MakeS('r'));
  A := MakeA('a');
  NamedA(A);
  NamedR(A);
  G := S;
  S := '';
  Writeln(' G ', GlobalCount);
  Named(G);
  Unnamed(G);
  NamedG(G);
  GO.Unnamed(G);
  Writeln(' G after ', GlobalCount);
end;

procedure ConstParameters;
var
  S: string;
begin
  Writeln('Const parameters');
  S := MakeS('c');
  G := S;
  GO.F := S;
  SetLength(GL, 1);
  GL[0] := S;
  S := '';
  ConstG(G);
  ConstG(GO.F);
  ConstG(GL[0]);
  GL := nil;
  GO.F := '';
  ConstG(G);
  Writeln(' StringRefCount(G) ', StringRefCount(G));
end;

procedure SetVar(var V: string);
begin
  V := MakeS('v');
end;

function Through: string;
begin
  Result := MakeS('t');
  G := Result;
end;

procedure Keep(const S: string);
begin
  G := S;
end;

procedure KeptResults;
var
  S: string;
  R: TRec;
  L: TArray<string>;
  SA: array[1..2] of string;
  P: PRec;
  I: Integer;
begin
  Writeln('Kept results');
  G := MakeS('g');
  Writeln(' a global ', GlobalCount);
  GO.F := MakeS('f');
  S := GO.F;
  Writeln(' a field ', StringRefCount(S) - 1);
  SetLength(L, 1);
  L[0] := MakeS('l');
  S := L[0];
  Writeln(' an element ', StringRefCount(S) - 1);
  R.S := MakeS('r');
  S := R.S;
  Writeln(' a local record''s field ', StringRefCount(S) - 1);
  SA[1] := MakeS('s');
  S := SA[1];
  Writeln(' a static array''s element ', StringRefCount(S) - 1);
  New(P);
  P^.S := MakeS('p');
  S := P^.S;
  Writeln(' a pointer''s target ', StringRefCount(S) - 1);
  Dispose(P);
  S := '';
  SetVar(S);
  Writeln(' a var parameter ', StringRefCount(S));
  S := Copy(MakeS('c'), 1, 2);
  Writeln(' a local ', StringRefCount(S));
  G := S + 'j';
  Writeln(' a join ', GlobalCount);
  G := IntToStr(42);
  Writeln(' IntToStr ', GlobalCount);
  GA := MakeA('b');
  Writeln(' a byte string ', StringRefCount(GA));
  for I := 1 to 2 do
  begin
    G := MakeS('i');
    Writeln(' a loop''s pass ', GlobalCount);
  end;
  Through;
  Writeln(' discarded ', GlobalCount);
  Keep(MakeS('k'));
  Writeln(' an argument ', GlobalCount);
  Writeln(' Length ', Length(Through));
  Writeln(' after ', GlobalCount);
  if Through = '' then
    Writeln;
  Writeln(' compared ', GlobalCount);
  S := Through + 'x';
  Writeln(' joined ', GlobalCount);
end;

procedure AfterKeptResults;
begin
  Writeln(' after the routine ', GlobalCount);
end;

function ResultConstant: string;
begin
  Result := 'r';
end;

function ResultConstantA: AnsiString;
begin
  Result := 'r';
end;

function ExitConstant: string;
begin
  Exit('e');
end;

function ExitConstantA: AnsiString;
begin
  Exit('e');
end;

procedure ValueAssigned(S: string; A: AnsiString);
begin
  S := 'v';
  A := 'v';
  Writeln(' a value parameter ', StringRefCount(S), ' ', StringRefCount(A));
end;

procedure Constants;
var
  S: string;
  A: AnsiString;
  U: UTF8String;
  R: RawByteString;
  RA: TRec;
  SA: array[1..2] of AnsiString;
  L: TArray<AnsiString>;
begin
  Writeln('Constants');
  A := 'lit';
  Writeln(' a byte string ', StringRefCount(A));
  R := A;
  Writeln(' a RawByteString of it ', StringRefCount(R));
  U := 'lit';
  R := 'raw';
  Writeln(' a UTF8String, a RawByteString ', StringRefCount(U), ' ', StringRefCount(R));
  A := 'x';
  Writeln(' a character ', StringRefCount(A));
  A := AnsiString('cast');
  Writeln(' a typecast ', StringRefCount(A));
  A := #200'q';
  Writeln(' beyond #127 ', StringRefCount(A));
  NamedA('a value parameter''s');
  RA.A := 'f';
  SA[1] := 's';
  Writeln(' a local record''s field, a static array''s element ', StringRefCount(RA.A), ' ', StringRefCount(SA[1]));
  ValueAssigned('', '');
  begin
    var V: AnsiString := 'inline';
    Writeln(' an inline variable ', StringRefCount(V));
  end;
  A := TypedA;
  S := TypedS;
  Writeln(' typed constants ', StringRefCount(A), ' ', StringRefCount(S));
  S := 'u';
  A := AnsiString(S);
  Writeln(' converted ', StringRefCount(A));
  GA := 'global';
  G := 'global';
  Writeln(' copied into globals ', StringRefCount(GA), ' ', GlobalCount);
  GO.F := 'field';
  GO.FA := 'field';
  Writeln(' into fields ', StringRefCount(GO.F), ' ', StringRefCount(GO.FA));
  SetLength(L, 1);
  L[0] := 'element';
  Writeln(' into an element ', StringRefCount(L[0]));
  S := ResultConstant;
  A := ResultConstantA;
  Writeln(' into Result ', StringRefCount(S), ' ', StringRefCount(A));
  S := ExitConstant;
  A := ExitConstantA;
  Writeln(' by Exit ', StringRefCount(S), ' ', StringRefCount(A));
  A := 'u';
  UniqueString(A);
  Writeln(' unique ', StringRefCount(A));
end;

begin
  GO := TObj.Create;
  Strings;
  ByteStrings;
  Others;
  ValueParameters;
  ConstParameters;
  KeptResults;
  AfterKeptResults;
  Constants;
  Writeln('main');
  G := MakeS('m');
  Writeln(' a global kept ', GlobalCount);
  Named(G);
  GO.Free;
  Writeln('end');
end.

(* Output:
Strings
 empty 0
 a constant's -1
 a constant -1
 a character -1
 made 1
 shared 2 2
 in an array too 4
 let go 1
 a call's result 1
 a join 1
 through a const parameter 1
 unique 1
Byte strings
 empty 0
 made 1
 shared 2
 a RawByteString too 3
 let go 1
 a UTF8String 1
 a call's result 1
Others
 a WideString 1
 through procedural values 1 1 0 -1
Value parameters
  named 2
 after 1
  written, before 2
  written, after 1
 after written 1
  read by a nested routine 2
  a method's named 2
  named -1
  named 2
  named byte string 2
  named RawByteString 2
 G 1
  named 2
  unnamed, G 1
  named, G 2
  a method's unnamed, G 1
 G after 1
Const parameters
  const 3
  const 3
  const 3
  const 1
 StringRefCount(G) 1
Kept results
 a global 2
 a field 2
 an element 2
 a local record's field 2
 a static array's element 2
 a pointer's target 2
 a var parameter 1
 a local 1
 a join 1
 IntToStr 2
 a byte string 2
 a loop's pass 2
 a loop's pass 2
 discarded 2
 an argument 2
 Length 2
 after 2
 compared 2
 joined 2
 after the routine 1
Constants
 a byte string -1
 a RawByteString of it -1
 a UTF8String, a RawByteString -1 -1
 a character -1
 a typecast -1
 beyond #127 -1
  named byte string -1
 a local record's field, a static array's element -1 -1
 a value parameter -1 -1
 an inline variable -1
 typed constants -1 -1
 converted 1
 copied into globals 1 1
 into fields 1 1
 into an element 1
 into Result 1 1
 by Exit 1 1
 unique 1
main
 a global kept 2
  named 3
end
*)
