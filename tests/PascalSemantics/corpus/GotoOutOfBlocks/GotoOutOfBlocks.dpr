program GotoOutOfBlocks;
{ A goto into or out of a block after an inline variable whose type needs finalization (a string, a variant, a dynamic
  array, an interface, an anonymous method, a record or an object type holding one, a managed record, a static array of
  them), or out of a for-in statement whose enumerator is freed or finalized (a class's, an interface's, a record's holding
  an interface), is E2127, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2127 for a goto Out of a Block With
  Inline Variables"): at the label for a goto ahead, once for all the gotos to it, and at a later goto ahead to it from
  frames of other kinds; at the goto for a goto back, unless E2127 was reported at the label. Not for an inline variable
  of a type that needs no finalization (an integer, a plain record, a short string, an object reference, a method
  pointer), one declared after the goto or before both, a goto within its block or from an inner block to it, a for-in
  loop over an array or with a plain record's enumerator, nor a for loop's inline variable. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TEvent = procedure of object;

  TRec = record
    I: IInterface;
  end;

  TPlainRec = record
    N: Integer;
  end;

  TObj = object
    I: IInterface;
  end;

  TMan = record
    N: Integer;
    class operator Initialize(out R: TMan);
    class operator Finalize(var R: TMan);
  end;

  TStatic = array[0..1] of IInterface;
  TProc = reference to procedure;

  TEnum = class
    FIndex: Integer;
    function MoveNext: Boolean;
    function GetCurrent: Integer;
    property Current: Integer read GetCurrent;
  end;

  TBag = class
    function GetEnumerator: TEnum;
  end;

  IEnum = interface
    function MoveNext: Boolean;
    function GetCurrent: Integer;
    property Current: Integer read GetCurrent;
  end;

  TIEnum = class(TInterfacedObject, IEnum)
    FIndex: Integer;
    function MoveNext: Boolean;
    function GetCurrent: Integer;
  end;

  TIBag = class
    function GetEnumerator: IEnum;
  end;

  TRecEnum = record
    FIndex: Integer;
    function MoveNext: Boolean;
    function GetCurrent: Integer;
    property Current: Integer read GetCurrent;
  end;

  TRecBag = record
    function GetEnumerator: TRecEnum;
  end;

  THeldEnum = record
    FIndex: Integer;
    FHeld: IInterface;
    function MoveNext: Boolean;
    function GetCurrent: Integer;
    property Current: Integer read GetCurrent;
  end;

  THeldBag = record
    function GetEnumerator: THeldEnum;
  end;

class operator TMan.Initialize(out R: TMan); begin R.N := 0; end;
class operator TMan.Finalize(var R: TMan); begin end;
function TEnum.MoveNext: Boolean; begin Inc(FIndex); Result := FIndex < 2; end;
function TEnum.GetCurrent: Integer; begin Result := FIndex; end;
function TBag.GetEnumerator: TEnum; begin Result := TEnum.Create; end;
function TIEnum.MoveNext: Boolean; begin Inc(FIndex); Result := FIndex < 2; end;
function TIEnum.GetCurrent: Integer; begin Result := FIndex; end;
function TIBag.GetEnumerator: IEnum; begin Result := TIEnum.Create; end;
function TRecEnum.MoveNext: Boolean; begin Inc(FIndex); Result := FIndex < 2; end;
function TRecEnum.GetCurrent: Integer; begin Result := FIndex; end;
function TRecBag.GetEnumerator: TRecEnum; begin Result.FIndex := -1; end;
function THeldEnum.MoveNext: Boolean; begin Inc(FIndex); Result := FIndex < 2; end;
function THeldEnum.GetCurrent: Integer; begin Result := FIndex; end;
function THeldBag.GetEnumerator: THeldEnum; begin Result.FIndex := -1; end;

procedure Kinds(K: Integer);
label L1, L2, L3, L4, L5, L6, L7, L8, L9, L10, L11, L12, L13, L14, L15;
begin
  begin
    var S: string := 'a';
    if S = 'a' then goto L1;
  end;
L1:
  begin
    var V: Variant := 1;
    if V = 1 then goto L2;
  end;
L2:
  begin
    var A: TArray<Integer> := nil;
    if A = nil then goto L3;
  end;
L3:
  begin
    var I: IInterface := nil;
    if I = nil then goto L4;
  end;
L4:
  begin
    var P: TProc := nil;
    if not Assigned(P) then goto L5;
  end;
L5:
  begin
    var R: TRec;
    if R.I = nil then goto L6;
  end;
L6:
  begin
    var O: TObj;
    if O.I = nil then goto L7;
  end;
L7:
  begin
    var M: TMan;
    if M.N = 0 then goto L8;
  end;
L8:
  begin
    var T: TStatic;
    if T[0] = nil then goto L9;
  end;
L9:
  begin
    var N: Integer := K;
    if N = 1 then goto L10;
  end;
L10:
  begin
    var R: TPlainRec;
    R.N := K;
    if R.N = 1 then goto L11;
  end;
L11:
  begin
    var S: ShortString := 'a';
    if S = 'a' then goto L12;
  end;
L12:
  begin
    var O: TObject := nil;
    if O = nil then goto L13;
  end;
L13:
  begin
    var E: TEvent := nil;
    if not Assigned(E) then goto L14;
  end;
L14:
  begin
    var A, B: Integer;
    var S, T: string;
    A := K; B := 2;
    if A < B then goto L15;
  end;
L15:
end;

procedure Places(K: Integer);
label Inside, Again, Before, After, Out1, Out2, Out3, Out4, Out5;
begin
  goto Inside;
  begin
    var S: string := 'a';
  Inside:
    Writeln(S);
  end;
  begin
    var S: string := 'a';
  Again:
    Inc(K);
    if K < 2 then goto Again;
    begin
      if K < 3 then goto Again;
    end;
  end;
Before:
  Inc(K);
  begin
    var S: string := 'a';
    if K < 4 then goto Before;
  end;
  begin
    if K = 5 then goto After;
    var S: string := 'a';
    Writeln(S);
  end;
After:
  begin
    var S: string := 'a';
    begin
      if K = 6 then goto Out1;
    end;
  end;
Out1:
  while K < 7 do
  begin
    var S: string := 'a';
    if K = 7 then goto Out2;
    Inc(K);
  end;
Out2:
  repeat
    var S: string := 'a';
    Inc(K);
    if K = 8 then goto Out3;
  until K > 8;
Out3:
  if K = 9 then
  begin
    var S: string := 'a';
    goto Out4;
  end;
Out4:
  case K of
    10:
      begin
        var S: string := 'a';
        goto Out5;
      end;
  end;
Out5:
end;

procedure SameBlock(K: Integer);
label Back, Ahead;
begin
  begin
  Back:
    Inc(K);
    var S: string := 'a';
    if K < 3 then goto Back;
  end;
  begin
    if K = 0 then goto Ahead;
    var S: string := 'a';
  Ahead:
    Inc(K);
  end;
end;

procedure Several(K: Integer);
label Out, Out1, Out2, Twice, L, Back;
begin
  begin
    var S: string := 'a';
    if S = 'a' then goto Out;
  end;
  begin
    var T: string := 'b';
    if T = 'b' then goto Out;
  end;
Out:
  begin
    var S: string := 'a';
    if S = 'a' then goto Out1;
    if S = 'b' then goto Out2;
  end;
Out1:
Out2:
  try
    if K = 0 then goto Twice;
  finally
  end;
  begin
    var S: string := 'a';
    if K = 1 then goto Twice;
  end;
Twice:
  begin
    var S: string := 'a';
    if K < 2 then goto L;
  end;
L:
  Inc(K);
  begin
    var T: string := 'a';
    if K < 3 then goto L;
  end;
  if K = 4 then goto Back;
Back:
  Inc(K);
  begin
    var S: string := 'a';
    if K < 5 then goto Back;
    if K < 6 then goto Back;
  end;
end;

procedure Loops(K: Integer);
label Out1, Out2, Out3, Out4, Out5, Out6, Out7, Next;
var
  B: TBag;
  IB: TIBag;
  RB: TRecBag;
  HB: THeldBag;
  X: Integer;
  A: TArray<IInterface>;
begin
  B := TBag.Create;
  for var Y in B do
    if Y = 1 then goto Out1;
Out1:
  for X in B do
    if X = 1 then goto Out2;
Out2:
  IB := TIBag.Create;
  for var Y in IB do
    if Y = 1 then goto Out3;
Out3:
  for var Y in HB do
    if Y = 1 then goto Out4;
Out4:
  for var Y in RB do
    if Y = 1 then goto Out5;
Out5:
  SetLength(A, 2);
  for var E in A do
    if E = nil then goto Out6;
Out6:
  for var I := 1 to 3 do
    if I = K then goto Out7;
Out7:
  for var Y in B do
  begin
    if Y = 0 then goto Next;
    Writeln(Y);
  Next:
  end;
  B.Free;
  IB.Free;
end;

procedure InTry;
label Out;
begin
  try
    var S: string := 'a';
    if S = 'a' then goto Out;
  Out:
  finally
  end;
end;

label MainOut;
begin
  begin
    var Y: string := 'a';
    if Y = 'a' then goto MainOut;
  end;
MainOut:
end.
