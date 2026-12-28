program StringCharacterAddresses;
(* @S[I] of a long string's or a byte string's character makes the string the variable's own first, as dcc64 37.0 makes
  it (TO-DO-PAS "Native Pascal: @S[I] of a String Made Its Own First, as dcc64"): a write through the address changes no
  other variable that held the string, a literal is copied, and an address only read makes the string its own too.
  Addr(S[I]) as @S[I]; a local, a literal, a record's field, a dynamic array's element, a value and a var parameter, a
  global, an object's field in a method, the main block's variable, a typed pointer that moves by an index (PS[1, 2]),
  and a unit's routine and initialization. A const parameter's string, a const record's field's too, is no variable's
  own, as dcc64 makes it no one's. Under {$R+} the string is made its own before its index is checked, an index outside
  it, an empty string's too, failing; under {$R-} an empty string's character's address is the index's offset from nil.
  The same at -O0 and -O2. *)

{$APPTYPE CONSOLE}
{$POINTERMATH ON}

uses
  System.SysUtils, StringCharacterAddressesUnit;

type
  TObj = class
    F: string;
    procedure M;
  end;
  TRec = record
    S: string;
  end;

var
  G, GT: string;
  GA, GAT: AnsiString;
  GO: TObj;

function MakeS(const T: string): string;
begin
  Result := T + '!';
end;

function MakeA(const T: AnsiString): AnsiString;
begin
  Result := T + '!';
end;

procedure TObj.M;
var
  P: PChar;
  T: string;
begin
  T := F;
  P := @F[1];
  P^ := 'm';
  WriteLn(' method field ', F, ' ', T);
end;

procedure ConstParam(const S: string);
var
  P: PChar;
begin
  P := @S[2];
  WriteLn(' const parameter ', P^);
end;

procedure ConstParamA(const S: AnsiString);
var
  P: PAnsiChar;
begin
  P := @S[2];
  WriteLn(' const byte parameter ', P^);
end;

procedure ConstRecord(const R: TRec);
var
  P: PChar;
begin
  P := @R.S[1];
  WriteLn(' const record field ', P^, ' ', StringRefCount(R.S));
end;

procedure ValueParam(S: string);
var
  P: PChar;
begin
  P := @S[2];
  P^ := 'v';
  WriteLn(' value parameter ', S, ' ', StringRefCount(S));
end;

procedure VarParam(var S: string);
var
  P: PChar;
begin
  P := @S[2];
  P^ := 'w';
end;

procedure Locals;
var
  S, T: string;
  A, B: AnsiString;
  P: PChar;
  PA: PAnsiChar;
  R: TRec;
  L: TArray<string>;
  Arr: array[0..1] of string;
  PS: PString;
begin
  WriteLn('locals');
  S := MakeS('abc');
  T := S;
  P := @S[2];
  P^ := 'x';
  WriteLn(' shared ', S, ' ', T, ' ', StringRefCount(S), ' ', StringRefCount(T));
  S := 'literal';
  P := @S[1];
  P^ := 'L';
  WriteLn(' literal ', S, ' ', StringRefCount(S));
  A := MakeA('abc');
  B := A;
  PA := @A[2];
  PA^ := 'y';
  WriteLn(' byte shared ', A, ' ', B, ' ', StringRefCount(A), ' ', StringRefCount(B));
  A := 'bytes';
  PA := @A[1];
  PA^ := 'B';
  WriteLn(' byte literal ', A, ' ', StringRefCount(A));
  S := MakeS('own');
  P := @S[1];
  P^ := 'O';
  WriteLn(' own ', S, ' ', StringRefCount(S));
  S := MakeS('addr');
  T := S;
  P := Addr(S[1]);
  P^ := 'A';
  WriteLn(' Addr ', S, ' ', T);
  S := MakeS('read');
  T := S;
  WriteLn(' read only ', PChar(@S[1]), ' ', StringRefCount(S), ' ', StringRefCount(T));
  R.S := MakeS('rec');
  T := R.S;
  P := @R.S[1];
  P^ := 'R';
  WriteLn(' record field ', R.S, ' ', T);
  SetLength(L, 1);
  L[0] := MakeS('elem');
  T := L[0];
  P := @L[0][1];
  P^ := 'E';
  WriteLn(' element ', L[0], ' ', T);
  Arr[0] := MakeS('p0');
  Arr[1] := MakeS('p1');
  T := Arr[1];
  PS := @Arr[0];
  P := @PS[1, 2];
  P^ := 'Q';
  WriteLn(' moved index ', Arr[1], ' ', T);
  S := MakeS('cp');
  T := S;
  ConstParam(S);
  WriteLn(' after const ', Pointer(S) = Pointer(T));
  ConstParamA(MakeA('cq'));
  R.S := S;
  ConstRecord(R);
  ValueParam(S);
  WriteLn(' after value ', S, ' ', StringRefCount(S));
  VarParam(S);
  WriteLn(' var parameter ', S, ' ', T);
end;

procedure Globals;
var
  P: PChar;
  PA: PAnsiChar;
begin
  WriteLn('globals');
  G := MakeS('glob');
  GT := G;
  P := @G[1];
  P^ := 'G';
  WriteLn(' global ', G, ' ', GT);
  GA := MakeA('glob');
  GAT := GA;
  PA := @GA[1];
  PA^ := 'H';
  WriteLn(' byte global ', GA, ' ', GAT);
  GO.F := MakeS('fld');
  GO.M;
end;

{$R+}
procedure Checked;
var
  S, T: string;
  A: AnsiString;
  P: PChar;
  PA: PAnsiChar;
begin
  WriteLn('checked');
  S := MakeS('z');
  T := S;
  try
    P := @S[5];
    WriteLn(' beyond ', P <> nil);
  except
    on E: Exception do WriteLn(' beyond ', E.ClassName, ' ', StringRefCount(S), ' ', StringRefCount(T));
  end;
  P := @S[2];
  WriteLn(' within ', P^);
  S := '';
  try
    P := @S[1];
    WriteLn(' empty ', P = nil);
  except
    on E: Exception do WriteLn(' empty ', E.ClassName);
  end;
  A := '';
  try
    PA := @A[1];
    WriteLn(' empty bytes ', PA = nil);
  except
    on E: Exception do WriteLn(' empty bytes ', E.ClassName);
  end;
end;
{$R-}

procedure Unchecked;
var
  S: string;
  A: AnsiString;
  P: PChar;
  PA: PAnsiChar;
begin
  WriteLn('unchecked');
  S := '';
  P := @S[1];
  WriteLn(' empty first ', P = nil);
  P := @S[3];
  WriteLn(' empty third ', NativeUInt(P));
  A := '';
  PA := @A[3];
  WriteLn(' empty bytes third ', NativeUInt(PA));
end;

var
  P: PChar;
  S, T: string;
begin
  GO := TObj.Create;
  Locals;
  Globals;
  Checked;
  Unchecked;
  WriteLn('main');
  S := MakeS('main');
  T := S;
  P := @S[1];
  P^ := 'M';
  WriteLn(' main ', S, ' ', T);
  UnitWrite;
  GO.Free;
  WriteLn('end');
end.

(* Output:
locals
 shared axc! abc! 1 1
 literal Literal 1
 byte shared ayc! abc! 1 1
 byte literal Bytes 1
 own Own! 1
 Addr Addr! addr!
 read only read! 1 1
 record field Rec! rec!
 element Elem! elem!
 moved index pQ! p1!
 const parameter p
 after const TRUE
 const byte parameter q
 const record field c 3
 value parameter cv! 1
 after value cp! 3
 var parameter cw! cp!
globals
 global Glob! glob!
 byte global Hlob! glob!
 method field mld! fld!
checked
 beyond ERangeError 1 1
 within !
 empty ERangeError
 empty bytes ERangeError
unchecked
 empty first TRUE
 empty third 4
 empty bytes third 2
main
 main Main! main!
 unit routine Unit unit
 unit global Init init
end
*)
