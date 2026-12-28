program StringRefCountsCopiedAndShared;
{ Strings' reference counts as dcc64 37.0 gives them where section 16, item 155 of the Language Reference listed them
  (TO-DO-PAS "Native Pascal: What Section 16, Item 155 Still Lists of String Counts, as dcc64"). A local variable that
  holds a constant's string keeps it (-1), and a copy of it into anything but a local is the copy's own (1): a global, a
  byte string's global, a class's field through a property's setter and directly, a dynamic array's element, a pointer's
  target, a function's Result and Exit's value, a var and an out parameter, a global record's field; a local record's
  field shares it; a string not a constant's is shared. A local whose address is taken,
  given to a const parameter, is not held for the call. S[I] := C with the character already there makes the string
  unique all the same, a constant's string or a shared one, and leaves it where it is already unique. The output is
  dcc64 37.0's, at -O0 and -O2. }

{$APPTYPE CONSOLE}

type
  TObj = class
  private
    FText: string;
    procedure SetText(const Value: string);
  public
    property Text: string read FText write SetText;
  end;
  TRec = record
    S: string;
    A: AnsiString;
  end;

var
  G: string;
  GA: AnsiString;
  D: array of string;
  GR: TRec;
  GU: UTF8String;

procedure TObj.SetText(const Value: string);
begin
  FText := Value;
end;

function Back(const S: string): string;
begin
  Result := S;
end;

procedure SetVar(var V: string; const S: string);
begin
  V := S;
end;

procedure SetOut(out V: string; const S: string);
begin
  V := S;
end;

function ByExit(const S: string): string;
begin
  Exit(S);
end;

function ByResultBytes(const A: AnsiString): AnsiString;
begin
  Result := A;
end;

procedure MoreCopies;
var
  S, T: string;
  A: AnsiString;
  U: UTF8String;
  R: TRec;
begin
  S := 'abc';
  SetOut(T, S);
  WriteLn('out ', StringRefCount(T), ' ', StringRefCount(S));
  T := ByExit(S);
  WriteLn('exit ', StringRefCount(T));
  GR.S := S;
  WriteLn('global field ', StringRefCount(GR.S));
  R.S := S;
  WriteLn('local field ', StringRefCount(R.S));
  A := 'abc';
  GR.A := A;
  WriteLn('global bytes field ', StringRefCount(GR.A));
  A := ByResultBytes(A);
  WriteLn('bytes result ', StringRefCount(A));
  U := 'abc';
  GU := U;
  WriteLn('utf8 ', StringRefCount(GU), ' ', StringRefCount(U));
  T := S;
  GR.S := T;
  WriteLn('second local ', StringRefCount(GR.S), ' ', StringRefCount(T));
end;

procedure Copies;
var
  S, T: string;
  A: AnsiString;
  O: TObj;
  P: ^string;
begin
  S := 'abc';
  WriteLn('local ', StringRefCount(S));
  G := S;
  WriteLn('global ', StringRefCount(G), ' ', StringRefCount(S), ' ', Pointer(G) = Pointer(S));
  A := 'abc';
  GA := A;
  WriteLn('global bytes ', StringRefCount(GA), ' ', StringRefCount(A));
  O := TObj.Create;
  O.Text := 'xyz';
  WriteLn('field ', StringRefCount(O.FText));
  O.FText := S;
  WriteLn('field direct ', StringRefCount(O.FText));
  SetLength(D, 1);
  D[0] := S;
  WriteLn('element ', StringRefCount(D[0]));
  New(P);
  P^ := S;
  WriteLn('target ', StringRefCount(P^));
  Dispose(P);
  T := Back(S);
  WriteLn('result ', StringRefCount(T));
  SetVar(T, S);
  WriteLn('var ', StringRefCount(T));
  T := S;
  WriteLn('local again ', StringRefCount(T));
  G := 'q' + S;
  T := G;
  G := T;
  WriteLn('not constant ', StringRefCount(G), ' ', StringRefCount(T));
  O.Free;
end;

procedure TakeConst(const S: string);
begin
  WriteLn('inside const ', StringRefCount(S));
end;

procedure TakeAddress(var V: string);
begin
end;

procedure AddressTaken;
var
  S, T: string;
  P: PString;
begin
  S := 'q';
  S := S + 'r';
  T := S;
  TakeConst(S);
  TakeAddress(S);
  WriteLn('after ', StringRefCount(S));
  P := @T;
  TakeConst(T);
  WriteLn('after address ', StringRefCount(T), ' ', P <> nil);
end;

procedure SameCharacter;
var
  S, T: string;
  A, B: AnsiString;
  Before: Pointer;
begin
  S := 'q';
  S := S + 'r';
  T := S;
  S[1] := S[1];
  WriteLn('same ', Pointer(S) = Pointer(T), ' ', StringRefCount(S), ' ', StringRefCount(T));
  S := 'lit';
  S[1] := 'l';
  WriteLn('same literal ', StringRefCount(S));
  A := 'q';
  A := A + 'r';
  B := A;
  A[1] := 'q';
  WriteLn('same bytes ', Pointer(A) = Pointer(B), ' ', StringRefCount(A), ' ', StringRefCount(B));
  S := 'q';
  S := S + 'r';
  Before := Pointer(S);
  S[1] := 'q';
  WriteLn('same unique ', Pointer(S) = Before, ' ', StringRefCount(S), ' ', S);
  S := 'q';
  S := S + 'r';
  T := S;
  S[2] := 'x';
  WriteLn('other ', Pointer(S) = Pointer(T), ' ', S, ' ', T);
end;

begin
  Copies;
  MoreCopies;
  AddressTaken;
  SameCharacter;
end.

(* Output:
local -1
global 1 -1 FALSE
global bytes 1 -1
field 1
field direct 1
element 1
target 1
result 1
var 1
local again -1
not constant 2 2
out 1 -1
exit 1
global field 1
local field -1
global bytes field 1
bytes result 2
utf8 1 -1
second local 1 -1
inside const 2
after 2
inside const 2
after address 2 TRUE
same FALSE 1 1
same literal 1
same bytes FALSE 1 1
same unique TRUE 1 qr
other FALSE qx qr
*)
