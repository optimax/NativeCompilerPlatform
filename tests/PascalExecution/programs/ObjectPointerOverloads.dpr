program ObjectPointerOverloads;
{ An object or an interface's value given to overloads of an untyped Pointer and of a class or an interface, as dcc64
  37.0 chooses (TO-DO-PAS "Native Pascal: An Object Given to Overloads of Pointer and a Distant Ancestor", its probes): an
  object to its ancestor's overload before the Pointer's however far up the ancestor is (TObject twelve levels up), to an
  interface's before the Pointer's, and so a record's Implicit operators from them; with a second argument the Pointer's
  overload where the other's loses values (Integer to Byte); an interface's value to an interface's overload before the
  Pointer's, and to a Variant's or a Byte's beside it before the Pointer's. Written for these checks. }
{$APPTYPE CONSOLE}

type
  T1 = class(TInterfacedObject) end;
  T2 = class(T1) end;
  T3 = class(T2) end;
  T4 = class(T3) end;
  T5 = class(T4) end;
  T6 = class(T5) end;
  T7 = class(T6) end;
  T8 = class(T7) end;
  T9 = class(T8) end;
  T10 = class(T9) end;
  T11 = class(T10) end;
  T12 = class(T11) end;
  I1 = interface end;
  I2 = interface(I1) end;
  I3 = interface(I2) end;
  TX = class(TInterfacedObject, I3) end;
  TPs = array of Pointer;
  TOs = array of TObject;
  TR = record
    class operator Implicit(P: Pointer): TR;
    class operator Implicit(O: TObject): TR;
  end;
  TR1 = record
    class operator Implicit(P: Pointer): TR1;
    class operator Implicit(O: T1): TR1;
  end;
  TRI = record
    class operator Implicit(P: Pointer): TRI;
    class operator Implicit(I: IInterface): TRI;
  end;
  TQ = record
    class operator Implicit(P: Pointer): TQ;
    class operator Implicit(O: TObject): TQ;
    class operator Implicit(I: IInterface): TQ;
  end;

class operator TR.Implicit(P: Pointer): TR; begin WriteLn('TR Pointer'); end;
class operator TR.Implicit(O: TObject): TR; begin WriteLn('TR TObject'); end;
class operator TR1.Implicit(P: Pointer): TR1; begin WriteLn('TR1 Pointer'); end;
class operator TR1.Implicit(O: T1): TR1; begin WriteLn('TR1 T1'); end;
class operator TRI.Implicit(P: Pointer): TRI; begin WriteLn('TRI Pointer'); end;
class operator TRI.Implicit(I: IInterface): TRI; begin WriteLn('TRI IInterface'); end;
class operator TQ.Implicit(P: Pointer): TQ; begin WriteLn('TQ Pointer'); end;
class operator TQ.Implicit(O: TObject): TQ; begin WriteLn('TQ TObject'); end;
class operator TQ.Implicit(I: IInterface): TQ; begin WriteLn('TQ IInterface'); end;

procedure A(P: Pointer); overload; begin WriteLn('A Pointer'); end;
procedure A(O: TObject); overload; begin WriteLn('A TObject'); end;
procedure B(P: Pointer); overload; begin WriteLn('B Pointer'); end;
procedure B(O: T1); overload; begin WriteLn('B T1'); end;
procedure C(P: Pointer); overload; begin WriteLn('C Pointer'); end;
procedure C(O: T4); overload; begin WriteLn('C T4'); end;
procedure E(P: Pointer; I: Integer); overload; begin WriteLn('E Pointer Integer'); end;
procedure E(O: TObject; B: Byte); overload; begin WriteLn('E TObject Byte'); end;
procedure F(const P: array of Pointer); overload; begin WriteLn('F open Pointer'); end;
procedure F(const O: array of TObject); overload; begin WriteLn('F open TObject'); end;
procedure G(const P: TPs); overload; begin WriteLn('G TPs'); end;
procedure G(const O: TOs); overload; begin WriteLn('G TOs'); end;
procedure H(P: Pointer); overload; begin WriteLn('H Pointer'); end;
procedure H(I: IInterface); overload; begin WriteLn('H IInterface'); end;
procedure J(const P: array of Pointer); overload; begin WriteLn('J open Pointer'); end;
procedure J(const I: array of IInterface); overload; begin WriteLn('J open IInterface'); end;
procedure K(P: Pointer; I: Integer); overload; begin WriteLn('K Pointer Integer'); end;
procedure K(X: IInterface; I: Int64); overload; begin WriteLn('K IInterface Int64'); end;
procedure L(P: Pointer; I: Integer); overload; begin WriteLn('L Pointer Integer'); end;
procedure L(X: IInterface; B: Byte); overload; begin WriteLn('L IInterface Byte'); end;
procedure M(P: Pointer; I: Integer); overload; begin WriteLn('M Pointer Integer'); end;
procedure M(X: IInterface; V: Variant); overload; begin WriteLn('M IInterface Variant'); end;
procedure N(P: Pointer); overload; begin WriteLn('N Pointer'); end;
procedure N(V: Variant); overload; begin WriteLn('N Variant'); end;
procedure TakeR(R: TR); begin end;
procedure TakeR1(R: TR1); begin end;

var
  O12: T12;
  O9: T9;
  O1: T1;
  O2: T2;
  X3: I3;
  X1: I1;
  I: Integer;
  R: TR;
  R1: TR1;
  RI: TRI;
  Q: TQ;

begin
  O12 := T12.Create; O9 := T9.Create; O1 := T1.Create; O2 := T2.Create; I := 1;
  X3 := TX.Create; X1 := X3;
  A(O12);
  A(O9);
  A(O1);
  B(O12);
  B(O9);
  C(O12);
  E(O1, I);
  E(O12, I);
  F([O12]);
  F([O1]);
  G([O12]);
  R := O12;
  R := O1;
  R1 := O12;
  R1 := O9;
  TakeR(O12);
  TakeR1(O12);
  H(O2);
  J([O2]);
  RI := O2;
  Q := O2;
  H(X3);
  K(X3, I);
  RI := X3;
  L(X1, I);
  M(X1, I);
  N(X1);
  L(X1, 300);
end.

(* Output:
A TObject
A TObject
A TObject
B T1
B T1
C T4
E Pointer Integer
E Pointer Integer
F open TObject
F open TObject
G TOs
TR TObject
TR TObject
TR1 T1
TR1 T1
TR TObject
TR1 T1
H IInterface
J open IInterface
TRI IInterface
TQ TObject
H IInterface
K IInterface Int64
TRI IInterface
L IInterface Byte
M IInterface Variant
N Variant
L IInterface Byte
*)
