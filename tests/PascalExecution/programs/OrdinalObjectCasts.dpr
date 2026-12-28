program OrdinalObjectCasts;

{ Typecasts between ordinals and objects or class references (TO-DO-PAS "Native Pascal: Typecasts Between Ordinals and
  Objects"): an ordinal of each size and kind (signed and unsigned integers of 1 to 8 bytes, Char, AnsiChar, Boolean,
  ByteBool, WordBool, LongBool, enumerations of 1, 2 and 4 bytes, a signed one, a subrange) cast to an object or a class
  reference is widened by its sign, a constant's too; an object or a class reference cast to an ordinal is cut to its
  size, a Boolean of any size true where the bytes it keeps are not 0, a constant object's where it is not nil, as
  dcc64 folds it. An object kept in a NativeInt and in a strings'
  objects as an integer, and read back (Word(L.Objects[0]), TObject(F) of a function's Word, as the VCL's TShortCutList
  stores its shortcuts). As places of one size: TObject(N) := O, NativeInt(O) := 5, Inc(NativeInt(O)), a var argument,
  a class reference's and a pointer's (Pointer(N) := P, Inc(NativeUInt(P))). Its expected output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.Classes;

type
  TE1 = (a1, b1, c1);
  TE2 = (a2, b2 = 40000);
  TE4 = (a4, b4 = 100000);
  TEN = (an = -5, bn = 5);
  TSub = -20..20;
  TFoo = class
    Tag: Integer;
    function Hello: string;
  end;
  TBar = class(TFoo)
  end;
  TFooClass = class of TFoo;

function TFoo.Hello: string;
begin
  Result := 'Hello from ' + ClassName;
end;

function ShortCutOf(const S: string): Word;
begin
  Result := Length(S) * 1000 + 16449;
end;

procedure SetObj(var X: TObject; Value: TObject);
begin
  X := Value;
end;

procedure SetNative(var X: NativeInt; Value: NativeInt);
begin
  X := Value;
end;

procedure SetClass(var X: TClass; Value: TClass);
begin
  X := Value;
end;

procedure Show(const Name: string; O: TObject; C: TClass);
begin
  WriteLn(Name, ' ', NativeUInt(O), ' ', NativeUInt(C));
end;

var
  S8: ShortInt; U8: Byte; S16: SmallInt; U16: Word; S32: Integer; U32: Cardinal; S64: Int64; U64: UInt64;
  NI: NativeInt; NU: NativeUInt;
  C: Char; AC: AnsiChar; B: Boolean; BB: ByteBool; WB: WordBool; LB: LongBool;
  E1: TE1; E2: TE2; E4: TE4; EN: TEN; SR: TSub;
  O: TObject; F: TFoo; CR: TClass; FC: TFooClass; P: Pointer;
  L: TStringList;
  I: Integer;

begin
  S8 := -2; Show('ShortInt', TObject(S8), TClass(S8));
  U8 := 254; Show('Byte', TObject(U8), TClass(U8));
  S16 := -3; Show('SmallInt', TObject(S16), TClass(S16));
  U16 := 65533; Show('Word', TObject(U16), TClass(U16));
  S32 := -4; Show('Integer', TObject(S32), TClass(S32));
  U32 := $FFFFFFFC; Show('Cardinal', TObject(U32), TClass(U32));
  S64 := -5; Show('Int64', TObject(S64), TClass(S64));
  U64 := $FFFFFFFFFFFFFFFB; Show('UInt64', TObject(U64), TClass(U64));
  NI := -6; Show('NativeInt', TObject(NI), TClass(NI));
  C := #$FFFE; Show('Char', TObject(C), TClass(C));
  AC := #$FE; Show('AnsiChar', TObject(AC), TClass(AC));
  B := True; Show('Boolean', TObject(B), TClass(B));
  B := False; Show('Boolean', TObject(B), TClass(B));
  U8 := $FE; BB := ByteBool(U8); Show('ByteBool', TObject(BB), TClass(BB));
  BB := True; Show('ByteBool', TObject(BB), TClass(BB));
  U16 := $1234; WB := WordBool(U16); Show('WordBool', TObject(WB), TClass(WB));
  LB := LongBool(-2); Show('LongBool', TObject(LB), TClass(LB));
  LB := False; Show('LongBool', TObject(LB), TClass(LB));
  E1 := c1; Show('TE1', TObject(E1), TClass(E1));
  E2 := b2; Show('TE2', TObject(E2), TClass(E2));
  E4 := b4; Show('TE4', TObject(E4), TClass(E4));
  EN := an; Show('TEN', TObject(EN), TClass(EN));
  SR := -7; Show('TSub', TObject(SR), TClass(SR));
  S16 := -9; F := TFoo(S16); FC := TFooClass(S16); WriteLn('TFoo ', NativeUInt(F), ' ', NativeUInt(FC));
  WriteLn('Constants ', NativeUInt(TObject(ShortInt(-2))), ' ', NativeUInt(TObject(Word(65533))), ' ', NativeUInt(TObject(-4)), ' ',
    NativeUInt(TObject(True)), ' ', NativeUInt(TObject('A')), ' ', NativeUInt(TObject(c1)), ' ', NativeUInt(TClass(-4)), ' ', NativeUInt(TClass(b2)));

  NU := $F1F2F3F4F5F6F7F8; O := TObject(NU); CR := TClass(NU);
  WriteLn(ShortInt(O), ' ', Byte(O), ' ', SmallInt(O), ' ', Word(O), ' ', Integer(O), ' ', Cardinal(O), ' ', Int64(O), ' ', UInt64(O), ' ', NativeInt(O));
  WriteLn(ShortInt(CR), ' ', Byte(CR), ' ', SmallInt(CR), ' ', Word(CR), ' ', Integer(CR), ' ', Cardinal(CR), ' ', Int64(CR), ' ', UInt64(CR), ' ', NativeInt(CR));
  WriteLn(Ord(Char(O)), ' ', Ord(AnsiChar(O)), ' ', Ord(ByteBool(O)), ' ', Ord(WordBool(O)), ' ', Ord(LongBool(O)));
  WriteLn(Ord(TE1(O)), ' ', Ord(TE2(O)), ' ', Ord(TE4(O)), ' ', Ord(TEN(O)), ' ', Ord(TSub(O)));
  WriteLn(Ord(Char(CR)), ' ', Ord(AnsiChar(CR)), ' ', Ord(ByteBool(CR)), ' ', Ord(WordBool(CR)), ' ', Ord(LongBool(CR)));
  WriteLn(Ord(TE1(CR)), ' ', Ord(TE2(CR)), ' ', Ord(TE4(CR)), ' ', Ord(TEN(CR)), ' ', Ord(TSub(CR)));
  WriteLn(Boolean(O), ' ', ByteBool(O), ' ', WordBool(O), ' ', LongBool(O), ' ', Boolean(CR), ' ', LongBool(CR));
  NU := $100; O := TObject(NU); CR := TClass(NU);
  WriteLn(Boolean(O), ' ', ByteBool(O), ' ', WordBool(O), ' ', LongBool(O), ' ', Boolean(CR), ' ', WordBool(CR));
  NU := $10000; O := TObject(NU);
  WriteLn(WordBool(O), ' ', LongBool(O));
  NU := $100000000; O := TObject(NU);
  WriteLn(LongBool(O), ' ', Boolean(O), ' ', Integer(O), ' ', Int64(O));
  if Boolean(TObject(NativeUInt(1))) then WriteLn('Boolean(1) is true');
  O := nil;
  if not LongBool(O) then WriteLn('LongBool(nil) is false');
  WriteLn(LongBool(TObject(0)), ' ', Boolean(TObject(0)), ' ', LongBool(TObject($100000000)), ' ', Boolean(TObject($100)), ' ',
    WordBool(TObject($10000)), ' ', Ord(LongBool(TObject(7))), ' ', Integer(TObject($100000005)), ' ',
    Ord(Char(TObject(65))), ' ', Ord(TE1(TObject(1))));

  F := TBar.Create;
  F.Tag := 42;
  NI := NativeInt(F);
  WriteLn(TFoo(NI).Hello, ' ', TFoo(NI).Tag, ' ', TObject(NI) = F, ' ', TObject(NI).ClassName);
  NI := 0;
  TObject(NI) := F;
  WriteLn(TFoo(NI).Tag, ' ', NI = NativeInt(F));
  O := nil;
  NativeInt(O) := NI;
  WriteLn(O.ClassName, ' ', O = F);
  NativeInt(O) := 5;
  Inc(NativeInt(O));
  Inc(NativeInt(O), 10);
  WriteLn(NativeInt(O));
  NI := 0;
  SetObj(TObject(NI), F);
  WriteLn(TFoo(NI).Tag);
  O := nil;
  SetNative(NativeInt(O), NativeInt(F));
  WriteLn(TFoo(O).Hello);
  CR := TBar;
  NI := NativeInt(CR);
  WriteLn(TClass(NI).ClassName, ' ', TClass(NI) = TBar);
  NI := 0;
  TClass(NI) := TFoo;
  WriteLn(TClass(NI).ClassName);
  CR := nil;
  NativeInt(CR) := NativeInt(FC);
  SetClass(TClass(NI), TBar);
  WriteLn(TClass(NI).ClassName, ' ', NativeUInt(CR));
  P := nil;
  NI := 40;
  Pointer(NI) := P;
  NativeInt(P) := 5;
  Inc(NativeUInt(P));
  WriteLn(NI, ' ', NativeInt(P));
  F.Free;

  L := TStringList.Create;
  U16 := 300;
  L.AddObject('a', TObject(U16));
  L.AddObject('Ctrl+A', TObject(ShortCutOf('Ctrl+A')));
  L.AddObject('b', TObject(-1));
  for I := 0 to L.Count - 1 do
    WriteLn(L[I], ' ', Integer(L.Objects[I]), ' ', Word(L.Objects[I]), ' ', Byte(L.Objects[I]), ' ', NativeInt(L.Objects[I]));
  case Word(L.Objects[1]) of
    22449: WriteLn('the shortcut');
  else
    WriteLn('another');
  end;
  WriteLn(Integer(L.Objects[0]) + 1, ' ', Word(L.Objects[0]) * 2);
  L.Free;
end.

(* Output:
ShortInt 18446744073709551614 18446744073709551614
Byte 254 254
SmallInt 18446744073709551613 18446744073709551613
Word 65533 65533
Integer 18446744073709551612 18446744073709551612
Cardinal 4294967292 4294967292
Int64 18446744073709551611 18446744073709551611
UInt64 18446744073709551611 18446744073709551611
NativeInt 18446744073709551610 18446744073709551610
Char 65534 65534
AnsiChar 254 254
Boolean 1 1
Boolean 0 0
ByteBool 18446744073709551614 18446744073709551614
ByteBool 18446744073709551615 18446744073709551615
WordBool 4660 4660
LongBool 18446744073709551615 18446744073709551615
LongBool 0 0
TE1 2 2
TE2 40000 40000
TE4 100000 100000
TEN 18446744073709551611 18446744073709551611
TSub 18446744073709551609 18446744073709551609
TFoo 18446744073709551607 18446744073709551607
Constants 18446744073709551614 65533 18446744073709551612 1 65 2 18446744073709551612 40000
-8 248 -2056 63480 -168364040 4126603256 -1012478732780767240 17434265340928784376 -1012478732780767240
-8 248 -2056 63480 -168364040 4126603256 -1012478732780767240 17434265340928784376 -1012478732780767240
63480 248 -8 -2056 -168364040
248 63480 -168364040 -8 -8
63480 248 -8 -2056 -168364040
248 63480 -168364040 -8 -8
TRUE TRUE TRUE TRUE TRUE TRUE
FALSE FALSE TRUE TRUE FALSE TRUE
FALSE TRUE
FALSE FALSE 0 4294967296
Boolean(1) is true
LongBool(nil) is false
FALSE FALSE TRUE TRUE TRUE -1 5 65 1
Hello from TBar 42 TRUE TBar
42 TRUE
TBar TRUE
16
42
Hello from TBar
TBar TRUE
TFoo
TBar 18446744073709551607
0 6
a 300 300 44 300
Ctrl+A 22449 22449 177 22449
b -1 65535 255 -1
the shortcut
301 600
*)
