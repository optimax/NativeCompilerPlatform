program OrdinalObjectCastErrors;
{ Typecasts between ordinals and objects, class references and interfaces (TO-DO-PAS "Native Pascal: Typecasts Between
  Ordinals and Objects"), with dcc64 37.0's diagnostics on its lines: an object or a class reference cast to and from an
  ordinal of any size and kind (an integer, a Char, a Boolean, a WordBool, an enumeration, a subrange) is taken, an
  interface only with an integer of 8 bytes, E2089 for the others; as a place, a typecast of one size is taken (an
  assignment, Inc, a var argument, an interface's too), and one of another size is E2064, E2197 as a var argument.
  Written for these checks. }

{$APPTYPE CONSOLE}

type
  TE1 = (a1, b1, c1);
  TSub = 10..20;
  TFoo = class
  end;
  TFooClass = class of TFoo;

procedure SetObj(var X: TObject);
begin
end;

procedure SetNI(var X: NativeInt);
begin
end;

procedure SetInt(var X: Integer);
begin
end;

var
  S8: ShortInt; U16: Word; S32: Integer; U32: Cardinal; NI: NativeInt; U64: UInt64;
  C: Char; B: Boolean; WB: WordBool; E1: TE1; SR: TSub;
  O: TObject; F: TFoo; CR: TClass; FC: TFooClass; II: IInterface;

begin
  O := TObject(S8);
  O := TObject(U16);
  O := TObject(C);
  O := TObject(B);
  O := TObject(WB);
  O := TObject(E1);
  O := TObject(SR);
  F := TFoo(U32);
  S8 := ShortInt(O);
  U16 := Word(O);
  S32 := Integer(O);
  C := Char(O);
  B := Boolean(O);
  WB := WordBool(O);
  E1 := TE1(O);
  SR := TSub(O);
  CR := TClass(S32);
  FC := TFooClass(B);
  S32 := Integer(CR);
  E1 := TE1(FC);
  II := IInterface(NI);
  U64 := UInt64(II);
  II := IInterface(S32);
  II := IInterface(B);
  S32 := Integer(II);
  C := Char(II);
  TObject(NI) := O;
  NativeInt(O) := 5;
  Inc(NativeInt(O));
  SetObj(TObject(NI));
  SetNI(NativeInt(CR));
  IInterface(NI) := II;
  SetNI(NativeInt(II));
  TObject(S32) := O;
  TObject(B) := O;
  Integer(O) := 5;
  Boolean(O) := True;
  TE1(CR) := b1;
  Inc(Integer(O));
  SetObj(TObject(S32));
  SetInt(Integer(O));
  TClass(U16) := TObject;
end.
