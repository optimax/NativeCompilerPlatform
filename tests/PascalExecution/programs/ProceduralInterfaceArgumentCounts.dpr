program ProceduralInterfaceArgumentCounts;

{ An interface argument through a typecast to a procedural type (TProc(P)(A), TProc(@Plain)(A)) and a reference to
  variable given a plain routine, method, class method, static method, procedural variable or method pointer, counted as
  dcc64 37.0 counts them (TO-DO-PAS "Native Pascal: An Interface Argument Through a Typecast to a Procedural Type and a
  reference to Variable Given a Plain Routine, Counted as dcc64's"): both value and const parameters, Native Pascal and
  COM interfaces, locals, globals, function results, fresh self-destroying objects, unused parameters, functions returning
  an interface, mixed value/const/COM parameters, and anonymous methods. dcc64 37.0's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IPas = interface
    ['{61111111-1111-4111-8111-111111111101}']
    function PasTag: Integer;
  end;

  ICom = interface(IUnknown)
    ['{61111111-1111-4111-8111-111111111102}']
    function ComTag: Integer; stdcall;
  end;

  TLogged = class(TObject, IInterface, IPas, ICom)
  public
    Name: string;
    Count: Integer;
    constructor Create(const AName: string);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function PasTag: Integer;
    function ComTag: Integer; stdcall;
  end;

  TAutoPas = class(TInterfacedObject, IPas)
  public
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function PasTag: Integer;
  end;

  TProcPas = procedure(X: IPas);
  TProcPasConst = procedure(const X: IPas);
  TProcCom = procedure(X: ICom);
  TProcComConst = procedure(const X: ICom);
  TProcMixed = procedure(X: IPas; const Y: IPas; Z: ICom);
  TFuncPas = function(X: IPas): IPas;
  TFuncCom = function(X: ICom): ICom;

  TMethPas = procedure(X: IPas) of object;
  TMethCom = procedure(X: ICom) of object;

  TRefPas = reference to procedure(X: IPas);
  TRefPas2 = reference to procedure(X: IPas);
  TRefPasConst = reference to procedure(const X: IPas);
  TRefCom = reference to procedure(X: ICom);
  TRefComConst = reference to procedure(const X: ICom);
  TRefMixed = reference to procedure(X: IPas; const Y: IPas; Z: ICom);
  TRefFuncPas = reference to function(X: IPas): IPas;
  TRefFuncCom = reference to function(X: ICom): ICom;
  TRefGen<T> = reference to procedure(X: IPas; const Y: T);

  THelper = class
  public
    procedure MethPas(X: IPas);
    procedure MethPasUnused(X: IPas);
    procedure MethCom(X: ICom);
    class procedure ClassPas(X: IPas);
    class procedure StaticPas(X: IPas); static;
  end;

var
  GLog: TLogged;
  GPas: IPas;
  GCom: ICom;

constructor TLogged.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
end;

function TLogged._AddRef: Integer;
begin
  Inc(Count);
  WriteLn('  addref ', Name, ' ', Count);
  Result := Count;
end;

function TLogged._Release: Integer;
begin
  Dec(Count);
  WriteLn('  release ', Name, ' ', Count);
  Result := Count;
end;

function TLogged.PasTag: Integer;
begin
  Result := Count;
end;

function TLogged.ComTag: Integer;
begin
  Result := Count;
end;

constructor TAutoPas.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TAutoPas.Destroy;
begin
  WriteLn('  destroy ', Name);
  inherited;
end;

function TAutoPas.PasTag: Integer;
begin
  Result := RefCount;
end;

procedure PlainPas(X: IPas);
begin
  WriteLn('  in PlainPas ', X.PasTag);
end;

procedure PlainPasUnused(X: IPas);
begin
  WriteLn('  in PlainPasUnused ', GLog.Count);
end;

procedure PlainPasConst(const X: IPas);
begin
  WriteLn('  in PlainPasConst ', X.PasTag);
end;

procedure PlainCom(X: ICom);
begin
  WriteLn('  in PlainCom ', X.ComTag);
end;

procedure PlainComUnused(X: ICom);
begin
  WriteLn('  in PlainComUnused ', GLog.Count);
end;

procedure PlainComConst(const X: ICom);
begin
  WriteLn('  in PlainComConst ', X.ComTag);
end;

procedure PlainMixed(X: IPas; const Y: IPas; Z: ICom);
begin
  WriteLn('  in PlainMixed ', X.PasTag, ' ', Y.PasTag, ' ', Z.ComTag);
end;

function EchoPas(X: IPas): IPas;
begin
  WriteLn('  in EchoPas ', X.PasTag);
  Result := X;
end;

function EchoCom(X: ICom): ICom;
begin
  WriteLn('  in EchoCom ', X.ComTag);
  Result := X;
end;

procedure PlainGenInt(X: IPas; const Y: Integer);
begin
  WriteLn('  in PlainGenInt ', X.PasTag, ' ', Y);
end;

procedure THelper.MethPas(X: IPas);
begin
  WriteLn('  in MethPas ', X.PasTag);
end;

procedure THelper.MethPasUnused(X: IPas);
begin
  WriteLn('  in MethPasUnused ', GLog.Count);
end;

procedure THelper.MethCom(X: ICom);
begin
  WriteLn('  in MethCom ', X.ComTag);
end;

class procedure THelper.ClassPas(X: IPas);
begin
  WriteLn('  in ClassPas ', X.PasTag);
end;

class procedure THelper.StaticPas(X: IPas);
begin
  WriteLn('  in StaticPas ', X.PasTag);
end;

function MakePas(L: TLogged): IPas;
begin
  Result := L;
end;

function MakeCom(L: TLogged): ICom;
begin
  Result := L;
end;

procedure TestTypecasts(L: TLogged);
var
  A: IPas;
  C: ICom;
  P: Pointer;
  F: TProcPas;
  ResP: IPas;
  ResC: ICom;
begin
  WriteLn('=== Typecast to Procedural Type ===');
  A := L;
  C := L;
  GPas := L;
  GCom := L;

  WriteLn('var F := PlainPas; F(A)');
  F := PlainPas;
  F(A);

  WriteLn('TProcPas(P)(A)');
  P := @PlainPas;
  TProcPas(P)(A);

  WriteLn('TProcPas(P)(GPas)');
  TProcPas(P)(GPas);

  WriteLn('TProcPas(@PlainPas)(A)');
  TProcPas(@PlainPas)(A);

  WriteLn('TProcPas(P)(MakePas(L))');
  TProcPas(P)(MakePas(L));

  WriteLn('TProcPas(@PlainPasUnused)(A)');
  TProcPas(@PlainPasUnused)(A);

  WriteLn('TProcPasConst(P)(A), (GPas), (@)');
  P := @PlainPasConst;
  TProcPasConst(P)(A);
  TProcPasConst(P)(GPas);
  TProcPasConst(@PlainPasConst)(A);

  WriteLn('TProcCom(P)(C), (GCom), (@), (MakeCom), (Unused)');
  P := @PlainCom;
  TProcCom(P)(C);
  TProcCom(P)(GCom);
  TProcCom(@PlainCom)(C);
  TProcCom(P)(MakeCom(L));
  TProcCom(@PlainComUnused)(C);

  WriteLn('TProcComConst(P)(C), (GCom), (@)');
  P := @PlainComConst;
  TProcComConst(P)(C);
  TProcComConst(P)(GCom);
  TProcComConst(@PlainComConst)(C);

  WriteLn('TProcMixed(@PlainMixed)(A, GPas, C)');
  TProcMixed(@PlainMixed)(A, GPas, C);

  WriteLn('TFuncPas(@EchoPas)(A)');
  ResP := TFuncPas(@EchoPas)(A);
  ResP := nil;

  WriteLn('TFuncCom(@EchoCom)(C)');
  ResC := TFuncCom(@EchoCom)(C);
  ResC := nil;

  WriteLn('fresh object via TProcPas(@PlainPas)');
  TProcPas(@PlainPas)(TAutoPas.Create('CastFresh'));

  A := nil;
  C := nil;
  GPas := nil;
  GCom := nil;
end;

procedure TestReferenceTo(L: TLogged);
var
  H: THelper;
  A, ResP: IPas;
  C, ResC: ICom;
  FP: TProcPas;
  MP: TMethPas;
  RP, RP2: TRefPas;
  RPOther: TRefPas2;
  RPC: TRefPasConst;
  RC: TRefCom;
  RCC: TRefComConst;
  RM: TRefMixed;
  RFP: TRefFuncPas;
  RFC: TRefFuncCom;
  RG: TRefGen<Integer>;
begin
  WriteLn('=== reference to Variable ===');
  H := THelper.Create;
  A := L;
  C := L;
  GPas := L;
  GCom := L;
  try
    WriteLn('RP := PlainPas; RP(A), RP(GPas)');
    RP := PlainPas;
    RP(A);
    RP(GPas);

    WriteLn('RP := PlainPasUnused; RP(A)');
    RP := PlainPasUnused;
    RP(A);

    WriteLn('RP := H.MethPas; RP(A)');
    RP := H.MethPas;
    RP(A);

    WriteLn('RP := H.MethPasUnused; RP(A)');
    RP := H.MethPasUnused;
    RP(A);

    WriteLn('RP := THelper.ClassPas; RP(A)');
    RP := THelper.ClassPas;
    RP(A);

    WriteLn('RP := THelper.StaticPas; RP(A)');
    RP := THelper.StaticPas;
    RP(A);

    WriteLn('FP := PlainPas; RP := FP; RP(A)');
    FP := PlainPas;
    RP := FP;
    RP(A);

    WriteLn('MP := H.MethPas; RP := MP; RP(A)');
    MP := H.MethPas;
    RP := MP;
    RP(A);

    WriteLn('RP2 := RP; RPOther := RP; both called');
    RP2 := RP;
    RP2(A);
    RPOther := RP;
    RPOther(A);

    WriteLn('RP := TProcPas(@PlainPas); RP(A)');
    RP := TProcPas(@PlainPas);
    RP(A);

    WriteLn('RP := anon used and unused');
    RP := procedure(X: IPas) begin WriteLn('  in anon ', X.PasTag); end;
    RP(A);
    RP := procedure(X: IPas) begin WriteLn('  in anon unused ', L.Count); end;
    RP(A);

    WriteLn('RPC := PlainPasConst; RPC(A), RPC(GPas)');
    RPC := PlainPasConst;
    RPC(A);
    RPC(GPas);

    WriteLn('RC := PlainCom; RC(C), RC(GCom)');
    RC := PlainCom;
    RC(C);
    RC(GCom);

    WriteLn('RC := PlainComUnused; RC(C)');
    RC := PlainComUnused;
    RC(C);

    WriteLn('RC := H.MethCom; RC(C)');
    RC := H.MethCom;
    RC(C);

    WriteLn('RCC := PlainComConst; RCC(C), RCC(GCom)');
    RCC := PlainComConst;
    RCC(C);
    RCC(GCom);

    WriteLn('RM := PlainMixed; RM(A, GPas, C)');
    RM := PlainMixed;
    RM(A, GPas, C);

    WriteLn('RFP := EchoPas; ResP := RFP(A)');
    RFP := EchoPas;
    ResP := RFP(A);
    ResP := nil;

    WriteLn('RFC := EchoCom; ResC := RFC(C)');
    RFC := EchoCom;
    ResC := RFC(C);
    ResC := nil;

    WriteLn('RG := PlainGenInt; RG(A, 9)');
    RG := PlainGenInt;
    RG(A, 9);

    WriteLn('fresh object via RP := PlainPas');
    RP := PlainPas;
    RP(TAutoPas.Create('RefFresh'));

    A := nil;
    C := nil;
    GPas := nil;
    GCom := nil;
  finally
    H.Free;
  end;
end;

begin
  GLog := TLogged.Create('L');
  try
    TestTypecasts(GLog);
    TestReferenceTo(GLog);
    WriteLn('final count=', GLog.Count);
  finally
    GLog.Free;
  end;
end.

(* Output:
=== Typecast to Procedural Type ===
  addref L 1
  addref L 2
  addref L 3
  addref L 4
var F := PlainPas; F(A)
  addref L 5
  in PlainPas 5
  release L 4
TProcPas(P)(A)
  addref L 5
  in PlainPas 5
  release L 4
TProcPas(P)(GPas)
  addref L 5
  in PlainPas 5
  release L 4
TProcPas(@PlainPas)(A)
  addref L 5
  in PlainPas 5
  release L 4
TProcPas(P)(MakePas(L))
  addref L 5
  addref L 6
  in PlainPas 6
  release L 5
TProcPas(@PlainPasUnused)(A)
  in PlainPasUnused 5
TProcPasConst(P)(A), (GPas), (@)
  in PlainPasConst 5
  in PlainPasConst 5
  in PlainPasConst 5
TProcCom(P)(C), (GCom), (@), (MakeCom), (Unused)
  addref L 6
  in PlainCom 6
  release L 5
  addref L 6
  in PlainCom 6
  release L 5
  addref L 6
  in PlainCom 6
  release L 5
  addref L 6
  addref L 7
  in PlainCom 7
  release L 6
  in PlainComUnused 6
TProcComConst(P)(C), (GCom), (@)
  in PlainComConst 6
  in PlainComConst 6
  in PlainComConst 6
TProcMixed(@PlainMixed)(A, GPas, C)
  addref L 7
  addref L 8
  in PlainMixed 8 8 8
  release L 7
  release L 6
TFuncPas(@EchoPas)(A)
  addref L 7
  in EchoPas 7
  addref L 8
  release L 7
  release L 6
TFuncCom(@EchoCom)(C)
  addref L 7
  in EchoCom 7
  addref L 8
  release L 7
  release L 6
fresh object via TProcPas(@PlainPas)
  in PlainPas 1
  destroy CastFresh
  release L 5
  release L 4
  release L 3
  release L 2
  release L 1
  release L 0
=== reference to Variable ===
  addref L 1
  addref L 2
  addref L 3
  addref L 4
RP := PlainPas; RP(A), RP(GPas)
  addref L 5
  addref L 6
  in PlainPas 6
  release L 5
  release L 4
  addref L 5
  addref L 6
  in PlainPas 6
  release L 5
  release L 4
RP := PlainPasUnused; RP(A)
  addref L 5
  in PlainPasUnused 5
  release L 4
RP := H.MethPas; RP(A)
  addref L 5
  addref L 6
  in MethPas 6
  release L 5
  release L 4
RP := H.MethPasUnused; RP(A)
  addref L 5
  in MethPasUnused 5
  release L 4
RP := THelper.ClassPas; RP(A)
  addref L 5
  addref L 6
  in ClassPas 6
  release L 5
  release L 4
RP := THelper.StaticPas; RP(A)
  addref L 5
  addref L 6
  in StaticPas 6
  release L 5
  release L 4
FP := PlainPas; RP := FP; RP(A)
  addref L 5
  addref L 6
  in PlainPas 6
  release L 5
  release L 4
MP := H.MethPas; RP := MP; RP(A)
  addref L 5
  addref L 6
  in MethPas 6
  release L 5
  release L 4
RP2 := RP; RPOther := RP; both called
  addref L 5
  addref L 6
  in MethPas 6
  release L 5
  release L 4
  addref L 5
  addref L 6
  in MethPas 6
  release L 5
  release L 4
RP := TProcPas(@PlainPas); RP(A)
  addref L 5
  addref L 6
  in PlainPas 6
  release L 5
  release L 4
RP := anon used and unused
  addref L 5
  in anon 5
  release L 4
  in anon unused 4
RPC := PlainPasConst; RPC(A), RPC(GPas)
  in PlainPasConst 4
  in PlainPasConst 4
RC := PlainCom; RC(C), RC(GCom)
  addref L 5
  addref L 6
  in PlainCom 6
  release L 5
  release L 4
  addref L 5
  addref L 6
  in PlainCom 6
  release L 5
  release L 4
RC := PlainComUnused; RC(C)
  addref L 5
  in PlainComUnused 5
  release L 4
RC := H.MethCom; RC(C)
  addref L 5
  addref L 6
  in MethCom 6
  release L 5
  release L 4
RCC := PlainComConst; RCC(C), RCC(GCom)
  in PlainComConst 4
  in PlainComConst 4
RM := PlainMixed; RM(A, GPas, C)
  addref L 5
  addref L 6
  addref L 7
  addref L 8
  in PlainMixed 8 8 8
  release L 7
  release L 6
  release L 5
  release L 4
RFP := EchoPas; ResP := RFP(A)
  addref L 5
  addref L 6
  in EchoPas 6
  addref L 7
  release L 6
  release L 5
  release L 4
RFC := EchoCom; ResC := RFC(C)
  addref L 5
  addref L 6
  in EchoCom 6
  addref L 7
  release L 6
  release L 5
  release L 4
RG := PlainGenInt; RG(A, 9)
  addref L 5
  addref L 6
  in PlainGenInt 6 9
  release L 5
  release L 4
fresh object via RP := PlainPas
  in PlainPas 2
  destroy RefFresh
  release L 3
  release L 2
  release L 1
  release L 0
final count=0
*)
