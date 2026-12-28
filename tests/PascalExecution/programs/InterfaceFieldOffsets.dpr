program InterfaceFieldOffsets;
{ Classes that list interfaces, laid out by the platform (TO-DO-PAS "Native Pascal: Classes Laid Out by the Platform's
  Rules"), which keeps no bytes for an interface a class lists, where Delphi's object holds 8 bytes for each after the
  class's own fields (first written for TO-DO-PAS "Native Pascal: A Class's Fields for Its Interfaces", when npas kept
  them empty at dcc64 37.0's offsets): one and several interfaces, after fields that end at no multiple of 8, in a packed class
  and under the A switch 1; an interface listed again by a descendant, IInterface among them; an interface listed with a
  descendant of it, in either order, through two levels, and with a sibling; implements by an interface's field, a getter and a class's field, beside interfaces the
  class implements itself; generic interfaces and a generic class; a class without fields of its own; a class of TObject
  that lists IInterface. Each field's offset in the object is printed, and how much the class's objects take beyond
  TObject's, then calls through the interfaces and the fields read. Written for these checks. }

{$APPTYPE CONSOLE}

type
  IFoo = interface
    ['{6A3C2B10-1111-4222-8333-944455556601}']
    function Foo: Integer;
  end;
  IBar = interface
    ['{6A3C2B10-1111-4222-8333-944455556602}']
    function Bar: Integer;
  end;
  IBaz = interface(IFoo)
    ['{6A3C2B10-1111-4222-8333-944455556603}']
    function Baz: Integer;
  end;
  IBaz2 = interface(IBaz)
    ['{6A3C2B10-1111-4222-8333-944455556604}']
    function Baz2: Integer;
  end;
  ISib = interface(IFoo)
    ['{6A3C2B10-1111-4222-8333-944455556605}']
    function Sib: Integer;
  end;
  IQux = interface
    ['{6A3C2B10-1111-4222-8333-944455556606}']
    function Qux: Integer;
  end;
  IGen<T> = interface
    procedure Put(const V: T);
  end;

  TFooImpl = class(TInterfacedObject, IFoo, IBaz)
    function Foo: Integer;
    function Baz: Integer;
  end;

  TPlain = class
    A: Byte;
  end;
  TPlainD = class(TPlain)
    B: Byte;
  end;

  { Inherited from TInterfacedObject, which lists IInterface. }
  TI0 = class(TInterfacedObject)
    G: Byte;
  end;
  { One interface, several. }
  TI1 = class(TInterfacedObject, IFoo)
    G: Byte;
    function Foo: Integer;
  end;
  TI1D = class(TI1)
    H: Byte;
  end;
  TI2 = class(TInterfacedObject, IFoo, IBar)
    G: Byte;
    function Foo: Integer;
    function Bar: Integer;
  end;
  TI2D = class(TI2)
    H: Byte;
  end;
  TI7 = class(TInterfacedObject, IFoo, IBar, IQux)
    A: Byte;
    B: Int64;
    C: Word;
    function Foo: Integer;
    function Bar: Integer;
    function Qux: Integer;
  end;
  TI7D = class(TI7)
    H: Byte;
  end;
  TP1 = packed class(TInterfacedObject, IFoo)
    A: Byte;
    function Foo: Integer;
  end;
  TP1D = packed class(TP1)
    H: Byte;
  end;
{$A1}
  TA1 = class(TInterfacedObject, IFoo)
    A: Byte;
    function Foo: Integer;
  end;
  TA1D = class(TA1)
    H: Byte;
  end;
{$A8}

  { Listed again by a descendant. }
  TI4 = class(TI1, IFoo)
    H: Byte;
  end;
  TI4D = class(TI4)
    K: Byte;
  end;
  TI4b = class(TI1, IBaz)
    H: Byte;
    function Baz: Integer;
  end;
  TI4bD = class(TI4b)
    K: Byte;
  end;
  TI5 = class(TInterfacedObject, IInterface)
    G: Byte;
  end;
  TI5D = class(TI5)
    H: Byte;
  end;

  { An interface with a descendant of it. }
  TI3 = class(TInterfacedObject, IBaz, IFoo)
    G: Byte;
    function Foo: Integer;
    function Baz: Integer;
  end;
  TI3D = class(TI3)
    H: Byte;
  end;
  TI3b = class(TInterfacedObject, IFoo, IBaz)
    G: Byte;
    function Foo: Integer;
    function Baz: Integer;
  end;
  TI3bD = class(TI3b)
    H: Byte;
  end;
  TS1 = class(TInterfacedObject, IFoo, IBar, IBaz)
    G: Byte;
    function Foo: Integer;
    function Bar: Integer;
    function Baz: Integer;
  end;
  TS1D = class(TS1)
    H: Byte;
  end;
  TS3 = class(TInterfacedObject, IFoo, IBaz2)
    G: Byte;
    function Foo: Integer;
    function Baz: Integer;
    function Baz2: Integer;
  end;
  TS3D = class(TS3)
    H: Byte;
  end;
  TS5 = class(TInterfacedObject, IBaz, ISib, IFoo)
    G: Byte;
    function Foo: Integer;
    function Baz: Integer;
    function Sib: Integer;
  end;
  TS5D = class(TS5)
    H: Byte;
  end;
  TNoRef = class(TObject, IInterface, IFoo)
    A: Byte;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Foo: Integer;
  end;
  TNoRefD = class(TNoRef)
    H: Byte;
  end;

  { implements. }
  TD1 = class(TInterfacedObject, IFoo)
    FImpl: IFoo;
    G: Byte;
    property Impl: IFoo read FImpl implements IFoo;
  end;
  TD1D = class(TD1)
    H: Byte;
  end;
  TD2 = class(TInterfacedObject, IFoo)
    FObj: TFooImpl;
    G: Byte;
    property Obj: TFooImpl read FObj implements IFoo;
  end;
  TD2D = class(TD2)
    H: Byte;
  end;
  TD3 = class(TInterfacedObject, IFoo, IBar)
    FImpl: IFoo;
    G: Byte;
    function Bar: Integer;
    property Impl: IFoo read FImpl implements IFoo;
  end;
  TD3D = class(TD3)
    H: Byte;
  end;
  TD4 = class(TInterfacedObject, IFoo)
    G: Byte;
    function GetImpl: IFoo;
    property Impl: IFoo read GetImpl implements IFoo;
  end;
  TD4D = class(TD4)
    H: Byte;
  end;
  TE3 = class(TInterfacedObject, IFoo, IBaz)
    FObj: TFooImpl;
    G: Byte;
    function Foo: Integer;
    function Baz: Integer;
    property Obj: TFooImpl read FObj implements IFoo;
  end;
  TE3D = class(TE3)
    H: Byte;
  end;
  TE4 = class(TInterfacedObject, IFoo, IBaz)
    FObj: TFooImpl;
    G: Byte;
    function Foo: Integer;
    property Obj: TFooImpl read FObj implements IBaz;
  end;
  TE4D = class(TE4)
    H: Byte;
  end;

  { Generic interfaces, a generic class. }
  TG1 = class(TInterfacedObject, IGen<Integer>, IGen<string>)
    G: Byte;
    procedure Put(const V: Integer); overload;
    procedure Put(const V: string); overload;
  end;
  TG1D = class(TG1)
    H: Byte;
  end;
  TGC<T> = class(TInterfacedObject, IGen<T>)
    X: T;
    procedure Put(const V: T);
  end;
  TGCD = class(TGC<Byte>)
    H: Byte;
  end;

  { No fields of its own. }
  TI6 = class(TInterfacedObject, IFoo)
    function Foo: Integer;
  end;
  TI6D = class(TI6)
    H: Byte;
  end;

function TFooImpl.Foo: Integer; begin Result := 100; end;
function TFooImpl.Baz: Integer; begin Result := 300; end;
function TI1.Foo: Integer; begin Result := 1 + G; end;
function TI2.Foo: Integer; begin Result := 1 + G; end;
function TI2.Bar: Integer; begin Result := 2 + G; end;
function TI7.Foo: Integer; begin Result := 1 + A; end;
function TI7.Bar: Integer; begin Result := 2 + C; end;
function TI7.Qux: Integer; begin Result := 4 + B; end;
function TP1.Foo: Integer; begin Result := 1 + A; end;
function TA1.Foo: Integer; begin Result := 1 + A; end;
function TI4b.Baz: Integer; begin Result := 3 + H; end;
function TI3.Foo: Integer; begin Result := 1 + G; end;
function TI3.Baz: Integer; begin Result := 3 + G; end;
function TI3b.Foo: Integer; begin Result := 1 + G; end;
function TI3b.Baz: Integer; begin Result := 3 + G; end;
function TS1.Foo: Integer; begin Result := 1 + G; end;
function TS1.Bar: Integer; begin Result := 2 + G; end;
function TS1.Baz: Integer; begin Result := 3 + G; end;
function TS3.Foo: Integer; begin Result := 1 + G; end;
function TS3.Baz: Integer; begin Result := 3 + G; end;
function TS3.Baz2: Integer; begin Result := 5 + G; end;
function TS5.Foo: Integer; begin Result := 1 + G; end;
function TS5.Baz: Integer; begin Result := 3 + G; end;
function TS5.Sib: Integer; begin Result := 6 + G; end;
function TNoRef.QueryInterface(const IID: TGUID; out Obj): HResult; begin if GetInterface(IID, Obj) then Result := 0 else Result := HResult($80004002); end;
function TNoRef._AddRef: Integer; begin Result := -1; end;
function TNoRef._Release: Integer; begin Result := -1; end;
function TNoRef.Foo: Integer; begin Result := 1 + A; end;
function TD3.Bar: Integer; begin Result := 2 + G; end;
function TD4.GetImpl: IFoo; begin Result := TFooImpl.Create; end;
function TE3.Foo: Integer; begin Result := 1 + G; end;
function TE3.Baz: Integer; begin Result := 3 + G; end;
function TE4.Foo: Integer; begin Result := 1 + G; end;
function TI6.Foo: Integer; begin Result := 7; end;

var
  PutTotal: Integer;

procedure TG1.Put(const V: Integer); begin PutTotal := PutTotal + V + G; end;
procedure TG1.Put(const V: string); begin PutTotal := PutTotal + Length(V) + G; end;
procedure TGC<T>.Put(const V: T); begin X := V; end;

function Off(O: TObject; F: Pointer): NativeInt;
begin
  Result := NativeInt(F) - NativeInt(Pointer(O));
end;

function Beyond(C: TClass): Integer;
begin
  Result := C.InstanceSize - TObject.InstanceSize;
end;

var
  P: TPlainD; I0: TI0; I1: TI1D; I2: TI2D; I7: TI7D; P1: TP1D; A1: TA1D;
  I4: TI4D; I4b: TI4bD; I5: TI5D; I3: TI3D; I3b: TI3bD; S1: TS1D; S3: TS3D; S5: TS5D; N: TNoRefD;
  D1: TD1D; D2: TD2D; D3: TD3D; D4: TD4D; E3: TE3D; E4: TE4D; G1: TG1D; GC: TGCD; I6: TI6D;
  F: IFoo; B: IBar; Z: IBaz; Q: IQux; Z2: IBaz2; S: ISib; GI: IGen<Integer>; GS: IGen<string>; GB: IGen<Byte>;
begin
  P := TPlainD.Create; P.A := 1; P.B := 2;
  WriteLn('plain: ', Off(P, @P.A), ' ', Off(P, @P.B), ' size ', Beyond(TPlain), ' ', Beyond(TPlainD));
  WriteLn('interfaced: ', Beyond(TInterfacedObject));
  I0 := TI0.Create; I0.G := 3;
  WriteLn('inherited: ', Off(I0, @I0.G), ' size ', Beyond(TI0));
  I1 := TI1D.Create; I1.G := 4; I1.H := 5;
  WriteLn('one: ', Off(I1, @I1.G), ' ', Off(I1, @I1.H), ' size ', Beyond(TI1), ' ', Beyond(TI1D));
  I2 := TI2D.Create; I2.G := 6; I2.H := 7;
  WriteLn('two: ', Off(I2, @I2.G), ' ', Off(I2, @I2.H), ' size ', Beyond(TI2), ' ', Beyond(TI2D));
  I7 := TI7D.Create; I7.A := 8; I7.B := 9; I7.C := 10; I7.H := 11;
  WriteLn('three: ', Off(I7, @I7.A), ' ', Off(I7, @I7.B), ' ', Off(I7, @I7.C), ' ', Off(I7, @I7.H), ' size ', Beyond(TI7), ' ', Beyond(TI7D));
  P1 := TP1D.Create; P1.A := 12; P1.H := 13;
  WriteLn('packed: ', Off(P1, @P1.A), ' ', Off(P1, @P1.H), ' size ', Beyond(TP1), ' ', Beyond(TP1D));
  A1 := TA1D.Create; A1.A := 14; A1.H := 15;
  WriteLn('A1: ', Off(A1, @A1.A), ' ', Off(A1, @A1.H), ' size ', Beyond(TA1), ' ', Beyond(TA1D));
  I4 := TI4D.Create; I4.G := 16; I4.H := 17; I4.K := 18;
  WriteLn('again: ', Off(I4, @I4.G), ' ', Off(I4, @I4.H), ' ', Off(I4, @I4.K), ' size ', Beyond(TI4), ' ', Beyond(TI4D));
  I4b := TI4bD.Create; I4b.G := 19; I4b.H := 20; I4b.K := 21;
  WriteLn('again descendant: ', Off(I4b, @I4b.G), ' ', Off(I4b, @I4b.H), ' ', Off(I4b, @I4b.K), ' size ', Beyond(TI4b), ' ', Beyond(TI4bD));
  I5 := TI5D.Create; I5.G := 22; I5.H := 23;
  WriteLn('again IInterface: ', Off(I5, @I5.G), ' ', Off(I5, @I5.H), ' size ', Beyond(TI5), ' ', Beyond(TI5D));
  I3 := TI3D.Create; I3.G := 24; I3.H := 25;
  WriteLn('descendant first: ', Off(I3, @I3.G), ' ', Off(I3, @I3.H), ' size ', Beyond(TI3), ' ', Beyond(TI3D));
  I3b := TI3bD.Create; I3b.G := 26; I3b.H := 27;
  WriteLn('descendant after: ', Off(I3b, @I3b.G), ' ', Off(I3b, @I3b.H), ' size ', Beyond(TI3b), ' ', Beyond(TI3bD));
  S1 := TS1D.Create; S1.G := 28; S1.H := 29;
  WriteLn('apart: ', Off(S1, @S1.G), ' ', Off(S1, @S1.H), ' size ', Beyond(TS1), ' ', Beyond(TS1D));
  S3 := TS3D.Create; S3.G := 30; S3.H := 31;
  WriteLn('two levels: ', Off(S3, @S3.G), ' ', Off(S3, @S3.H), ' size ', Beyond(TS3), ' ', Beyond(TS3D));
  S5 := TS5D.Create; S5.G := 32; S5.H := 33;
  WriteLn('siblings: ', Off(S5, @S5.G), ' ', Off(S5, @S5.H), ' size ', Beyond(TS5), ' ', Beyond(TS5D));
  N := TNoRefD.Create; N.A := 36; N.H := 37;
  WriteLn('of TObject: ', Off(N, @N.A), ' ', Off(N, @N.H), ' size ', Beyond(TNoRef), ' ', Beyond(TNoRefD));
  D1 := TD1D.Create; D1.FImpl := TFooImpl.Create; D1.G := 38; D1.H := 39;
  // Less the interface's field, 16 bytes in Native Pascal and 8 in Delphi.
  WriteLn('implements field: ', Off(D1, @D1.G) - SizeOf(IFoo), ' ', Off(D1, @D1.H) - SizeOf(IFoo), ' size ', Beyond(TD1) - SizeOf(IFoo), ' ',
    Beyond(TD1D) - SizeOf(IFoo));
  D2 := TD2D.Create; D2.FObj := TFooImpl.Create; D2.G := 40; D2.H := 41;
  WriteLn('implements class: ', Off(D2, @D2.G), ' ', Off(D2, @D2.H), ' size ', Beyond(TD2), ' ', Beyond(TD2D));
  D3 := TD3D.Create; D3.FImpl := TFooImpl.Create; D3.G := 42; D3.H := 43;
  WriteLn('implements beside: ', Off(D3, @D3.G) - SizeOf(IFoo), ' ', Off(D3, @D3.H) - SizeOf(IFoo), ' size ', Beyond(TD3) - SizeOf(IFoo), ' ',
    Beyond(TD3D) - SizeOf(IFoo));
  D4 := TD4D.Create; D4.G := 44; D4.H := 45;
  WriteLn('implements getter: ', Off(D4, @D4.G), ' ', Off(D4, @D4.H), ' size ', Beyond(TD4), ' ', Beyond(TD4D));
  E3 := TE3D.Create; E3.FObj := TFooImpl.Create; E3.G := 46; E3.H := 47;
  WriteLn('implements shared: ', Off(E3, @E3.G), ' ', Off(E3, @E3.H), ' size ', Beyond(TE3), ' ', Beyond(TE3D));
  E4 := TE4D.Create; E4.FObj := TFooImpl.Create; E4.G := 48; E4.H := 49;
  WriteLn('implements descendant: ', Off(E4, @E4.G), ' ', Off(E4, @E4.H), ' size ', Beyond(TE4), ' ', Beyond(TE4D));
  G1 := TG1D.Create; G1.G := 50; G1.H := 51;
  WriteLn('generic: ', Off(G1, @G1.G), ' ', Off(G1, @G1.H), ' size ', Beyond(TG1), ' ', Beyond(TG1D));
  GC := TGCD.Create; GC.X := 52; GC.H := 53;
  WriteLn('generic class: ', Off(GC, @GC.X), ' ', Off(GC, @GC.H), ' size ', Beyond(TGC<Byte>), ' ', Beyond(TGCD));
  I6 := TI6D.Create; I6.H := 54;
  WriteLn('no fields: ', Off(I6, @I6.H), ' size ', Beyond(TI6), ' ', Beyond(TI6D));

  F := I1; WriteLn('calls one: ', F.Foo, ' ', I1.H);
  F := I2; B := I2; WriteLn('calls two: ', F.Foo, ' ', B.Bar, ' ', I2.H);
  F := I7; B := I7; Q := I7; WriteLn('calls three: ', F.Foo, ' ', B.Bar, ' ', Q.Qux, ' ', I7.H);
  F := P1; WriteLn('calls packed: ', F.Foo, ' ', P1.H);
  F := A1; WriteLn('calls A1: ', F.Foo, ' ', A1.H);
  F := I4; WriteLn('calls again: ', F.Foo, ' ', I4.K);
  F := I4b; Z := I4b; WriteLn('calls again descendant: ', F.Foo, ' ', Z.Foo, ' ', Z.Baz, ' ', I4b.K);
  F := I3; Z := I3; WriteLn('calls descendant first: ', F.Foo, ' ', Z.Foo, ' ', Z.Baz, ' ', I3.H);
  F := I3b; Z := I3b; WriteLn('calls descendant after: ', F.Foo, ' ', Z.Baz, ' ', I3b.H);
  F := S1; B := S1; Z := S1; WriteLn('calls apart: ', F.Foo, ' ', B.Bar, ' ', Z.Baz, ' ', S1.H);
  F := S3; Z2 := S3; WriteLn('calls two levels: ', F.Foo, ' ', Z2.Baz, ' ', Z2.Baz2, ' ', S3.H);
  F := S5; Z := S5; S := S5; WriteLn('calls siblings: ', F.Foo, ' ', Z.Baz, ' ', S.Sib, ' ', S.Foo, ' ', S5.H);
  F := N; WriteLn('calls of TObject: ', F.Foo, ' ', N.H);
  F := D1; WriteLn('calls implements field: ', F.Foo, ' ', D1.H);
  F := D2; WriteLn('calls implements class: ', F.Foo, ' ', D2.H);
  F := D3; B := D3; WriteLn('calls implements beside: ', F.Foo, ' ', B.Bar, ' ', D3.H);
  F := D4; WriteLn('calls implements getter: ', F.Foo, ' ', D4.H);
  F := E3; Z := E3; WriteLn('calls implements shared: ', F.Foo, ' ', Z.Foo, ' ', Z.Baz, ' ', E3.H);
  F := E4; Z := E4; WriteLn('calls implements descendant: ', F.Foo, ' ', Z.Foo, ' ', Z.Baz, ' ', E4.H);
  GI := G1; GS := G1; GI.Put(1000); GS.Put('abc'); WriteLn('calls generic: ', PutTotal, ' ', G1.H);
  GB := GC; GB.Put(99); WriteLn('calls generic class: ', GC.X, ' ', GC.H);
  F := I6; WriteLn('calls no fields: ', F.Foo, ' ', I6.H);
  F := nil; B := nil; Z := nil; Q := nil; Z2 := nil; S := nil; GI := nil; GS := nil; GB := nil;
  P.Free;
  N.Free;
end.

{ The offsets and sizes below are the platform's, not dcc64 37.0's: no bytes for the interfaces a class lists (none here
  is a COM interface), and each field right after the one before it, an ancestor's last field's too. dcc64's were, line by
  line: plain: 8 16 size 8 16; interfaced: 16; inherited: 24 size 24; one: 24 40 size 32 40; two: 24 48 size 40 48;
  three: 24 32 40 72 size 64 72; packed: 24 40 size 32 40; A1: 24 40 size 32 40; again: 24 40 56 size 48 56; again
  descendant: 24 40 56 size 48 56; again IInterface: 24 40 size 32 40; descendant first: 24 40 size 32 40; descendant
  after: 24 40 size 32 40; apart: 24 48 size 40 48; two levels: 24 40 size 32 40; siblings: 24 48 size 40 48; of TObject:
  8 24 size 16 24; implements field: 24 32 size 24 32; implements class: 32 48 size 40 48; implements beside: 24 40 size
  32 40; implements getter: 24 32 size 24 32; implements shared: 32 48 size 40 48; implements descendant: 32 56 size 48
  56; generic: 24 48 size 40 48; generic class: 24 40 size 32 40; no fields: 32 size 24 32. The calls are as dcc64's. }

(* Output:
plain: 8 9 size 8 8
interfaced: 8
inherited: 12 size 8
one: 12 13 size 8 8
two: 12 13 size 8 8
three: 12 16 24 26 size 24 24
packed: 12 13 size 8 8
A1: 12 13 size 8 8
again: 12 13 14 size 8 8
again descendant: 12 13 14 size 8 8
again IInterface: 12 13 size 8 8
descendant first: 12 13 size 8 8
descendant after: 12 13 size 8 8
apart: 12 13 size 8 8
two levels: 12 13 size 8 8
siblings: 12 13 size 8 8
of TObject: 8 9 size 8 8
implements field: 16 17 size 16 16
implements class: 24 25 size 24 24
implements beside: 16 17 size 16 16
implements getter: 12 13 size 8 8
implements shared: 24 25 size 24 24
implements descendant: 24 25 size 24 24
generic: 12 13 size 8 8
generic class: 12 13 size 8 8
no fields: 12 size 8 8
calls one: 5 5
calls two: 7 8 7
calls three: 9 12 13 11
calls packed: 13 13
calls A1: 15 15
calls again: 17 18
calls again descendant: 20 20 23 21
calls descendant first: 25 25 27 25
calls descendant after: 27 29 27
calls apart: 29 30 31 29
calls two levels: 31 33 35 31
calls siblings: 33 35 38 33 33
calls of TObject: 37 37
calls implements field: 100 39
calls implements class: 100 41
calls implements beside: 100 44 43
calls implements getter: 100 45
calls implements shared: 47 47 49 47
calls implements descendant: 49 49 300 49
calls generic: 1103 51
calls generic class: 99 53
calls no fields: 7 54
*)
