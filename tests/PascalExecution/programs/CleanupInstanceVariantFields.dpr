program CleanupInstanceVariantFields;
{ A class's Variant and OleVariant fields read as Unassigned after CleanupInstance, as dcc64 37.0 leaves them (TO-DO-PAS
  "Native Pascal: A Variant Field Read After CleanupInstance, as dcc64?", the user's answer (c) of 2026-11-30): in an
  override of FreeInstance, the class's own Variants and its ancestor's, whatever they held (a string, an integer, a
  real, an OleVariant's string, an interface, Null, none), a record's, a static array's, a static array of records' and
  a two-dimensional array's, read VarType 0 and VarIsEmpty True after CleanupInstance, the other bytes of an integer that
  is the class's field or an array's element kept (its VInteger), the interface's object destroyed by it; the fields that
  are not Variants (an Integer, a record's Integer) and a class var keep their values. A record holding a Variant beside
  another Variant or an interface has its other bytes 0 in npas (the Language Reference's section 16, item 599), which this program does
  not read. Written for these checks; the output is dcc64's at -O0 and -O2. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  IThing = interface
    procedure Hello;
  end;

  TThing = class(TInterfacedObject, IThing)
    destructor Destroy; override;
    procedure Hello;
  end;

  TRec = record
    V: Variant;
    N: Integer;
    O: OleVariant;
  end;

  TBase = class
    BV: Variant;
    BN: Integer;
  end;

  TMiddle = class(TBase)
    MN: Integer;
  end;

  TFoo = class(TMiddle)
    VS: Variant;
    VI: Variant;
    VD: Variant;
    VO: OleVariant;
    VU: Variant;
    VN: Variant;
    VE: Variant;
    R: TRec;
    A: array[0..1] of Variant;
    RA: array[0..1] of TRec;
    M: array[1..2, 0..1] of Variant;
    N: Integer;
    class var CV: Variant;
    procedure FreeInstance; override;
  end;

destructor TThing.Destroy;
begin
  WriteLn('  TThing destroyed');
  inherited;
end;

procedure TThing.Hello;
begin
  WriteLn('  hello');
end;

procedure Show(const Name: string; const V: Variant);
begin
  WriteLn(Name, ' VarType ', VarType(V), ' empty ', VarIsEmpty(V));
end;

procedure ShowInteger(const Name: string; const V: Variant);
begin
  WriteLn(Name, ' VarType ', VarType(V), ' empty ', VarIsEmpty(V), ' VInteger ', TVarData(V).VInteger);
end;

procedure TFoo.FreeInstance;
begin
  WriteLn('FreeInstance');
  CleanupInstance;
  Show('BV', BV);
  Show('VS', VS);
  ShowInteger('VI', VI);
  Show('VD', VD);
  Show('VO', VO);
  Show('VU', VU);
  Show('VN', VN);
  Show('VE', VE);
  Show('R.V', R.V);
  Show('R.O', R.O);
  WriteLn('R.N ', R.N);
  ShowInteger('A[0]', A[0]);
  Show('A[1]', A[1]);
  Show('RA[0].V', RA[0].V);
  Show('RA[1].V', RA[1].V);
  Show('RA[1].O', RA[1].O);
  Show('M[1, 0]', M[1, 0]);
  ShowInteger('M[2, 1]', M[2, 1]);
  WriteLn('RA[1].N ', RA[1].N, ' BN ', BN, ' MN ', MN, ' N ', N);
  WriteLn('CV ', VarType(CV), ' ', CV);
  inherited FreeInstance;
  WriteLn('freed');
end;

var
  F: TFoo;
  U: IThing;
begin
  try
    TFoo.CV := 'class' + IntToStr(0);
    F := TFoo.Create;
    F.BV := 'base' + IntToStr(1);
    F.BN := 3;
    F.MN := 4;
    F.VS := 'abc' + IntToStr(F.N + 1);
    F.VI := 5;
    F.VD := 2.5;
    F.VO := 'ole' + IntToStr(2);
    U := TThing.Create;
    F.VU := U;
    U := nil;
    F.VN := Null;
    F.R.V := 'rec' + IntToStr(3);
    F.R.N := 7;
    F.R.O := 6;
    F.A[0] := 11;
    F.A[1] := 'arr' + IntToStr(4);
    F.RA[0].V := 12;
    F.RA[1].V := 'ra' + IntToStr(5);
    F.RA[1].N := 9;
    F.RA[1].O := 'rao' + IntToStr(6);
    F.M[1, 0] := 'm' + IntToStr(10);
    F.M[2, 1] := 21;
    F.N := 42;
    F.Free;
    WriteLn('CV after ', VarType(TFoo.CV), ' ', TFoo.CV);
    WriteLn('end');
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
FreeInstance
  TThing destroyed
BV VarType 0 empty TRUE
VS VarType 0 empty TRUE
VI VarType 0 empty TRUE VInteger 5
VD VarType 0 empty TRUE
VO VarType 0 empty TRUE
VU VarType 0 empty TRUE
VN VarType 0 empty TRUE
VE VarType 0 empty TRUE
R.V VarType 0 empty TRUE
R.O VarType 0 empty TRUE
R.N 7
A[0] VarType 0 empty TRUE VInteger 11
A[1] VarType 0 empty TRUE
RA[0].V VarType 0 empty TRUE
RA[1].V VarType 0 empty TRUE
RA[1].O VarType 0 empty TRUE
M[1, 0] VarType 0 empty TRUE
M[2, 1] VarType 0 empty TRUE VInteger 21
RA[1].N 9 BN 3 MN 4 N 42
CV 258 class0
freed
CV after 258 class0
end
*)
