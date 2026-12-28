unit InlineGenericAndNestedCopiesA;
{ The unit of InlineGenericAndNestedCopies: counted types, generic routines, generic types' methods, old-style objects'
  methods, a recursive inline routine and inline routines declaring an anonymous method, built both from source and as
  a .nlib (TO-DO-PAS "Native Pascal: A Generic or Nested Inline Routine's Called Copy, as dcc64"). }

interface

uses
  SysUtils, Variants;

type
  TCounted = class(TObject, IInterface)
    FName: string;
    FCount: Integer;
    constructor Create(const AName: string);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;

  TRec = record
    N: Integer;
    I: IInterface;
  end;

  TM = record
    N: Integer;
    class operator Initialize(out R: TM);
    class operator Finalize(var R: TM);
    class operator Assign(var D: TM; const [ref] S: TM);
  end;

  TProc = reference to procedure;

  IShow = interface
    ['{81B2C3D4-E5F6-4071-8293-A4B5C6D7E801}']
    procedure Show(I: IInterface);
  end;

  TUUtil = class
    class procedure UGenI<T>(I: IInterface); inline;
    class procedure UGenT<T>(X: T); inline;
    class procedure UGenWriteT<T>(X: T); inline;
  end;

  TUGenBox<T> = class(TInterfacedObject, IShow)
    procedure EarlyCaller(const I: IInterface; const X: T);
    procedure EarlyI(I: IInterface); inline;
    procedure TakeI(I: IInterface); inline;
    procedure TakeT(X: T); inline;
    procedure WriteI(I: IInterface); inline;
    procedure WriteT(X: T); inline;
    procedure Show(I: IInterface); inline;
    procedure SetPI(I: IInterface); inline;
    function GetPB(I: IInterface): Boolean; inline;
    property PI: IInterface write SetPI;
    property PB[I: IInterface]: Boolean read GetPB;
    procedure GM<U>(I: IInterface); inline;
  end;

  TUGenRec<T> = record
    F: Integer;
    procedure TakeI(I: IInterface); inline;
    procedure TakeT(X: T); inline;
    procedure WriteT(X: T); inline;
    procedure SetPI(I: IInterface); inline;
    property PI: IInterface write SetPI;
  end;

  TUOldObj = object
    F: Integer;
    constructor Init;
    procedure EarlyCaller(const I: IInterface);
    procedure TakeI(I: IInterface); inline;
    procedure WriteI(I: IInterface); inline;
    procedure TakeV(V: Variant); inline;
    procedure TakeR(R: TRec); inline;
    procedure TakeS(S: string); inline;
    procedure TakeM(M: TM); inline;
    {$INLINE OFF}
    procedure DeclOff(I: IInterface); inline;
    {$INLINE ON}
    procedure ImplOff(I: IInterface); inline;
  end;

  TUOldSub = object(TUOldObj)
    procedure CallInh(const I: IInterface);
  end;

function NewI(const Name: string): IInterface;
function MakeV(const I: IInterface): Variant;
function MakeR(const I: IInterface): TRec;
function MakeS(const T: string): string;
procedure URec(I: IInterface; D: Integer); inline;
procedure CallUnitAnons(const A: IInterface);

implementation

constructor TCounted.Create(const AName: string);
begin
  FName := AName;
end;

function TCounted.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
end;

function TCounted._AddRef: Integer;
begin
  Inc(FCount);
  Result := FCount;
  Writeln('    addref ', FName, ' ', FCount);
end;

function TCounted._Release: Integer;
begin
  Dec(FCount);
  Result := FCount;
  Writeln('    release ', FName, ' ', FCount);
  if FCount = 0 then
  begin
    Writeln('    ', FName, ' freed');
    Destroy;
  end;
end;

class operator TM.Initialize(out R: TM);
begin
  R.N := 0;
  Writeln('    init');
end;

class operator TM.Finalize(var R: TM);
begin
  Writeln('    final ', R.N);
end;

class operator TM.Assign(var D: TM; const [ref] S: TM);
begin
  Writeln('    assign ', S.N);
  D.N := S.N;
end;

function NewI(const Name: string): IInterface;
begin
  Result := TCounted.Create(Name);
end;

function MakeV(const I: IInterface): Variant;
begin
  Result := I;
end;

function MakeR(const I: IInterface): TRec;
begin
  Result.N := 1;
  Result.I := I;
end;

function MakeS(const T: string): string;
begin
  Result := T + '!';
end;

class procedure TUUtil.UGenI<T>(I: IInterface);
begin
  Writeln('  in UGenI ', I <> nil, ' ', SizeOf(T));
end;

class procedure TUUtil.UGenT<T>(X: T);
var
  Y: T;
begin
  Y := X;
  Writeln('  in UGenT');
end;

class procedure TUUtil.UGenWriteT<T>(X: T);
begin
  Writeln('  in UGenWriteT');
  X := Default(T);
  Writeln('  in UGenWriteT wrote');
end;

procedure TUGenBox<T>.EarlyCaller(const I: IInterface; const X: T);
begin
  Writeln(' UGenBox.EarlyI before body'); EarlyI(I); Writeln(' after');
end;

procedure TUGenBox<T>.EarlyI(I: IInterface);
begin
  Writeln('  in UGenBox.EarlyI ', I <> nil);
end;

procedure TUGenBox<T>.TakeI(I: IInterface);
begin
  Writeln('  in UGenBox.TakeI ', I <> nil);
end;

procedure TUGenBox<T>.TakeT(X: T);
var
  Y: T;
begin
  Y := X;
  Writeln('  in UGenBox.TakeT');
end;

procedure TUGenBox<T>.WriteI(I: IInterface);
begin
  Writeln('  in UGenBox.WriteI ', I <> nil);
  I := nil;
  Writeln('  in UGenBox.WriteI wrote');
end;

procedure TUGenBox<T>.WriteT(X: T);
begin
  Writeln('  in UGenBox.WriteT');
  X := Default(T);
  Writeln('  in UGenBox.WriteT wrote');
end;

procedure TUGenBox<T>.Show(I: IInterface);
begin
  Writeln('  in UGenBox.Show ', I <> nil);
end;

procedure TUGenBox<T>.SetPI(I: IInterface);
begin
  Writeln('  in UGenBox.SetPI ', I <> nil);
end;

function TUGenBox<T>.GetPB(I: IInterface): Boolean;
begin
  Result := I <> nil;
end;

procedure TUGenBox<T>.GM<U>(I: IInterface);
begin
  Writeln('  in UGenBox.GM ', I <> nil, ' ', SizeOf(U));
end;

procedure TUGenRec<T>.TakeI(I: IInterface);
begin
  Writeln('  in UGenRec.TakeI ', I <> nil);
end;

procedure TUGenRec<T>.TakeT(X: T);
var
  Y: T;
begin
  Y := X;
  Writeln('  in UGenRec.TakeT');
end;

procedure TUGenRec<T>.WriteT(X: T);
begin
  Writeln('  in UGenRec.WriteT');
  X := Default(T);
  Writeln('  in UGenRec.WriteT wrote');
end;

procedure TUGenRec<T>.SetPI(I: IInterface);
begin
  Writeln('  in UGenRec.SetPI ', I <> nil);
end;

constructor TUOldObj.Init;
begin
  F := 1;
end;

procedure TUOldObj.EarlyCaller(const I: IInterface);
begin
  Writeln(' UOldObj.TakeI before body'); TakeI(I); Writeln(' after');
end;

procedure TUOldObj.TakeI(I: IInterface);
begin
  Writeln('  in UOldObj.TakeI ', I <> nil);
end;

procedure TUOldObj.WriteI(I: IInterface);
begin
  Writeln('  in UOldObj.WriteI ', I <> nil);
  I := nil;
  Writeln('  in UOldObj.WriteI wrote');
end;

procedure TUOldObj.TakeV(V: Variant);
begin
  Writeln('  in UOldObj.TakeV ', TVarData(V).VType);
end;

procedure TUOldObj.TakeR(R: TRec);
begin
  Writeln('  in UOldObj.TakeR ', R.N);
end;

procedure TUOldObj.TakeS(S: string);
begin
  Writeln('  in UOldObj.TakeS ', StringRefCount(S));
end;

procedure TUOldObj.TakeM(M: TM);
begin
  Writeln('  in UOldObj.TakeM ', M.N);
end;

procedure TUOldObj.DeclOff(I: IInterface);
begin
  Writeln('  in UOldObj.DeclOff ', I <> nil);
end;

{$INLINE OFF}
procedure TUOldObj.ImplOff(I: IInterface);
begin
  Writeln('  in UOldObj.ImplOff ', I <> nil);
end;
{$INLINE ON}

procedure TUOldSub.CallInh(const I: IInterface);
begin
  Writeln(' UOldSub inherited TakeI'); inherited TakeI(I); Writeln(' after');
end;

procedure URec(I: IInterface; D: Integer);
begin
  Writeln('  in URec ', I <> nil, ' ', D);
  if D > 0 then URec(I, D - 1);
end;

procedure UAnonCapI(I: IInterface); inline;
var
  P: TProc;
begin
  P := procedure begin Writeln('   in UAnonCapI ', I <> nil); end;
  P();
end;

procedure UAnonCapV(V: Variant); inline;
var
  P: TProc;
begin
  P := procedure begin Writeln('   in UAnonCapV ', TVarData(V).VType); end;
  P();
end;

procedure UAnonCapR(R: TRec); inline;
var
  P: TProc;
begin
  P := procedure begin Writeln('   in UAnonCapR ', R.N); end;
  P();
end;

procedure UAnonCapM(M: TM); inline;
var
  P: TProc;
begin
  P := procedure begin Writeln('   in UAnonCapM ', M.N); end;
  P();
end;

procedure CallUnitAnons(const A: IInterface);
type
  TPI = procedure(I: IInterface);
  TPV = procedure(V: Variant);
  TPR = procedure(R: TRec);
  TPM = procedure(M: TM);
var
  PI: TPI;
  PV: TPV;
  PR: TPR;
  PM: TPM;
  V: Variant;
  R: TRec;
  M: TM;
begin
  V := A;
  R.N := 3; R.I := A;
  M.N := 4;
  PI := UAnonCapI;
  Writeln(' UAnonCapI direct'); UAnonCapI(A); Writeln(' after');
  Writeln(' UAnonCapI via PI'); PI(A); Writeln(' after');
  PV := UAnonCapV;
  Writeln(' UAnonCapV(V) direct'); UAnonCapV(V); Writeln(' after');
  Writeln(' UAnonCapV(V) via PV'); PV(V); Writeln(' after');
  PR := UAnonCapR;
  Writeln(' UAnonCapR(R) direct'); UAnonCapR(R); Writeln(' after');
  Writeln(' UAnonCapR(R) via PR'); PR(R); Writeln(' after');
  PM := UAnonCapM;
  Writeln(' UAnonCapM(M) direct'); UAnonCapM(M); Writeln(' after');
  Writeln(' UAnonCapM(M) via PM'); PM(M); Writeln(' after');
  V := Unassigned;
  R.I := nil;
end;

end.
