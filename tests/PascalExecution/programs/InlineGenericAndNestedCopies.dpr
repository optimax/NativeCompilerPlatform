program InlineGenericAndNestedCopies;
{ Generic routines, generic types' methods, old-style objects' methods, nested routines, recursive inline routines and
  inline routines declaring a nested routine or an anonymous method: each gets a called copy beside its expanded copy
  where dcc64 37.0 also calls it, so that expanded calls and other calls both count as dcc64 37.0 counts them
  (TO-DO-PAS "Native Pascal: A Generic or Nested Inline Routine's Called Copy, as dcc64"). Built both from its unit's
  source and against its unit's .nlib. The output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  SysUtils, Variants, InlineGenericAndNestedCopiesA;

type
  TProcI = procedure(I: IInterface);
  TProcV = procedure(V: Variant);
  TProcR = procedure(R: TRec);
  TProcM = procedure(M: TM);
  TProcS = procedure(S: string);
  TMethI = procedure(I: IInterface) of object;
  TMethV = procedure(V: Variant) of object;
  TMethR = procedure(R: TRec) of object;
  TMethS = procedure(S: string) of object;
  TMethM = procedure(M: TM) of object;

  TUtil = class
    class procedure EarlyCaller(const I: IInterface);
    class procedure GenI<T>(I: IInterface); inline;
    class procedure GenT<T>(X: T); inline;
    class procedure GenWriteT<T>(X: T); inline;
    class procedure GenAddr<T>(I: IInterface); inline;
    class procedure GenAddrT<T>(X: T); inline;
    class procedure GenV<T>(V: Variant); inline;
    class procedure GenR<T>(R: TRec); inline;
    class procedure GenRec<T>(I: IInterface; D: Integer); inline;
  end;

  TGenBox<T> = class(TInterfacedObject, IShow)
    procedure EarlyCaller(const I: IInterface);
    procedure EarlyI(I: IInterface); inline;
    procedure TakeI(I: IInterface); inline;
    procedure TakeV(V: Variant); inline;
    procedure TakeR(R: TRec); inline;
    procedure WriteR(R: TRec); inline;
    procedure TakeS(S: string); inline;
    procedure WriteS(S: string); inline;
    procedure Show(I: IInterface); inline;
    procedure SetPI(I: IInterface); inline;
    function GetPB(I: IInterface): Boolean; inline;
    property PI: IInterface write SetPI;
    property PB[I: IInterface]: Boolean read GetPB;
    procedure GM<U>(I: IInterface); inline;
  end;

  TGenRec<T> = record
    F: Integer;
    procedure TakeI(I: IInterface); inline;
    procedure TakeR(R: TRec); inline;
    procedure GM<U>(I: IInterface); inline;
  end;

  TOldObj = object
    F: Integer;
    constructor Init;
    procedure EarlyCaller(const I: IInterface);
    procedure TakeI(I: IInterface); inline;
    procedure WriteI(I: IInterface); inline;
    procedure TakeV(V: Variant); inline;
    procedure WriteV(V: Variant); inline;
    procedure TakeR(R: TRec); inline;
    procedure WriteR(R: TRec); inline;
    procedure TakeS(S: string); inline;
    procedure TakeM(M: TM); inline;
    procedure CallSelf(const I: IInterface);
  end;

  TWithNested = class
    procedure RunNested(const A: IInterface);
  end;

class procedure TUtil.EarlyCaller(const I: IInterface);
begin
  Writeln(' TUtil.GenI before body'); GenI<Integer>(I); Writeln(' after');
  Writeln(' TUtil.GenT before body'); GenT<IInterface>(I); Writeln(' after');
end;

class procedure TUtil.GenI<T>(I: IInterface);
begin
  Writeln('  in GenI ', I <> nil, ' ', SizeOf(T));
end;

class procedure TUtil.GenT<T>(X: T);
var
  Y: T;
begin
  Y := X;
  Writeln('  in GenT');
end;

class procedure TUtil.GenWriteT<T>(X: T);
begin
  Writeln('  in GenWriteT');
  X := Default(T);
  Writeln('  in GenWriteT wrote');
end;

class procedure TUtil.GenAddr<T>(I: IInterface);
begin
  Writeln('  in GenAddr ', I <> nil, ' ', SizeOf(T));
end;

class procedure TUtil.GenAddrT<T>(X: T);
var
  Y: T;
begin
  Y := X;
  Writeln('  in GenAddrT');
end;

class procedure TUtil.GenV<T>(V: Variant);
begin
  Writeln('  in GenV ', TVarData(V).VType, ' ', SizeOf(T));
end;

class procedure TUtil.GenR<T>(R: TRec);
begin
  Writeln('  in GenR ', R.N, ' ', SizeOf(T));
end;

class procedure TUtil.GenRec<T>(I: IInterface; D: Integer);
begin
  Writeln('  in GenRec ', I <> nil, ' ', D);
  if D > 0 then GenRec<T>(I, D - 1);
end;

procedure TGenBox<T>.EarlyCaller(const I: IInterface);
begin
  Writeln(' GenBox.EarlyI before body'); EarlyI(I); Writeln(' after');
  Writeln(' GenBox.PI before body'); PI := I; Writeln(' after');
end;

procedure TGenBox<T>.EarlyI(I: IInterface);
begin
  Writeln('  in GenBox.EarlyI ', I <> nil);
end;

procedure TGenBox<T>.TakeI(I: IInterface);
begin
  Writeln('  in GenBox.TakeI ', I <> nil);
end;

procedure TGenBox<T>.TakeV(V: Variant);
begin
  Writeln('  in GenBox.TakeV ', TVarData(V).VType);
end;

procedure TGenBox<T>.TakeR(R: TRec);
begin
  Writeln('  in GenBox.TakeR ', R.N);
end;

procedure TGenBox<T>.WriteR(R: TRec);
begin
  R.N := 5;
  Writeln('  in GenBox.WriteR ', R.N);
end;

procedure TGenBox<T>.TakeS(S: string);
begin
  Writeln('  in GenBox.TakeS ', StringRefCount(S));
end;

procedure TGenBox<T>.WriteS(S: string);
begin
  Writeln('  in GenBox.WriteS ', StringRefCount(S));
  S := S + 'x';
  Writeln('  in GenBox.WriteS wrote ', StringRefCount(S));
end;

procedure TGenBox<T>.Show(I: IInterface);
begin
  Writeln('  in GenBox.Show ', I <> nil);
end;

procedure TGenBox<T>.SetPI(I: IInterface);
begin
  Writeln('  in GenBox.SetPI ', I <> nil);
end;

function TGenBox<T>.GetPB(I: IInterface): Boolean;
begin
  Result := I <> nil;
end;

procedure TGenBox<T>.GM<U>(I: IInterface);
begin
  Writeln('  in GenBox.GM ', I <> nil, ' ', SizeOf(U));
end;

procedure TGenRec<T>.TakeI(I: IInterface);
begin
  Writeln('  in GenRec.TakeI ', I <> nil);
end;

procedure TGenRec<T>.TakeR(R: TRec);
begin
  Writeln('  in GenRec.TakeR ', R.N);
end;

procedure TGenRec<T>.GM<U>(I: IInterface);
begin
  Writeln('  in GenRec.GM ', I <> nil, ' ', SizeOf(U));
end;

constructor TOldObj.Init;
begin
  F := 1;
end;

procedure TOldObj.EarlyCaller(const I: IInterface);
begin
  Writeln(' OldObj.TakeI before body'); TakeI(I); Writeln(' after');
end;

procedure TOldObj.TakeI(I: IInterface);
begin
  Writeln('  in OldObj.TakeI ', I <> nil);
end;

procedure TOldObj.WriteI(I: IInterface);
begin
  Writeln('  in OldObj.WriteI ', I <> nil);
  I := nil;
  Writeln('  in OldObj.WriteI wrote');
end;

procedure TOldObj.TakeV(V: Variant);
begin
  Writeln('  in OldObj.TakeV ', TVarData(V).VType);
end;

procedure TOldObj.WriteV(V: Variant);
begin
  V := 1;
  Writeln('  in OldObj.WriteV');
end;

procedure TOldObj.TakeR(R: TRec);
begin
  Writeln('  in OldObj.TakeR ', R.N);
end;

procedure TOldObj.WriteR(R: TRec);
begin
  R.N := 5;
  Writeln('  in OldObj.WriteR ', R.N);
end;

procedure TOldObj.TakeS(S: string);
begin
  Writeln('  in OldObj.TakeS ', StringRefCount(S));
end;

procedure TOldObj.TakeM(M: TM);
begin
  Writeln('  in OldObj.TakeM ', M.N);
end;

procedure TOldObj.CallSelf(const I: IInterface);
begin
  Writeln(' OldObj Self.TakeI'); TakeI(I); Writeln(' after');
end;

procedure TWithNested.RunNested(const A: IInterface);
  procedure Inner(I: IInterface); inline; forward;
  procedure Early;
  begin
    Writeln(' Meth.Inner before body'); Inner(A); Writeln(' after');
  end;
  procedure Inner(I: IInterface); inline;
  begin
    Writeln('  in Meth.Inner ', I <> nil);
  end;
begin
  Early;
  Writeln(' Meth.Inner after body'); Inner(A); Writeln(' after');
end;

procedure OuterWithUnusedNested(I: IInterface); inline;
  procedure Local;
  begin
    Writeln('   in Local');
  end;
begin
  Writeln('  in OuterWithUnusedNested ', I <> nil);
end;

procedure OuterWithAnonNonCap(I: IInterface); inline;
var
  P: TProc;
begin
  Writeln('  in OuterWithAnonNonCap ', I <> nil);
  P := procedure begin Writeln('   in Anon'); end;
  P();
end;

procedure OuterWithAnonCapLocal(I: IInterface); inline;
var
  K: Integer;
  P: TProc;
begin
  K := 2;
  Writeln('  in OuterWithAnonCapLocal ', I <> nil);
  P := procedure begin Writeln('   in Anon ', K); end;
  P();
end;

procedure AnonNonCapIWrite(I: IInterface); inline;
var
  K: Integer;
  P: TProc;
begin
  K := 5;
  P := procedure begin Writeln('   in Anon ', K); end;
  Writeln('  in AnonNonCapIWrite ', I <> nil);
  I := nil;
  P();
end;

procedure AnonCapEarly(I: IInterface); inline; forward;

procedure CallAnonCapEarly(const A: IInterface);
begin
  Writeln(' AnonCapEarly before body'); AnonCapEarly(A); Writeln(' after');
end;

procedure AnonCapEarly(I: IInterface); inline;
var
  P: TProc;
begin
  Writeln('  in AnonCapEarly ', I <> nil);
  P := procedure begin Writeln('   in Anon ', I <> nil); end;
  P();
end;

procedure AnonCapWriteI(I: IInterface); inline;
var
  P: TProc;
begin
  Writeln('  in AnonCapWriteI ', I <> nil);
  P := procedure begin Writeln('   in Anon ', I <> nil); I := nil; end;
  P();
  Writeln('  after P ', I <> nil);
end;

procedure AnonCapIOuterWrite(I: IInterface); inline;
var
  P: TProc;
begin
  P := procedure begin Writeln('   in Anon ', I <> nil); end;
  P();
  I := nil;
  P();
end;

procedure AnonCapV(V: Variant); inline;
var
  P: TProc;
begin
  P := procedure begin Writeln('   in Anon V ', TVarData(V).VType); end;
  P();
end;

procedure AnonCapWriteV(V: Variant); inline;
var
  P: TProc;
begin
  P := procedure begin Writeln('   in Anon WV ', TVarData(V).VType); V := 1; end;
  P();
end;

procedure AnonCapR(R: TRec); inline;
var
  P: TProc;
begin
  P := procedure begin Writeln('   in Anon R ', R.N); end;
  P();
end;

procedure AnonCapWriteR(R: TRec); inline;
var
  P: TProc;
begin
  P := procedure begin Writeln('   in Anon WR ', R.N); R.I := nil; end;
  P();
end;

procedure AnonCapM(M: TM); inline;
var
  P: TProc;
begin
  P := procedure begin Writeln('   in Anon M ', M.N); end;
  P();
end;

procedure AnonCapS(S: string); inline;
var
  P: TProc;
begin
  P := procedure begin Writeln('   in Anon S ', StringRefCount(S)); end;
  P();
end;

procedure AnonCapWriteS(S: string); inline;
var
  P: TProc;
begin
  P := procedure begin Writeln('   in Anon WS ', StringRefCount(S)); S := S + 'x'; end;
  P();
end;

procedure TopRec(I: IInterface; D: Integer); inline;
begin
  Writeln('  in TopRec ', I <> nil, ' ', D);
  if D > 0 then TopRec(I, D - 1);
end;

procedure MutualB(I: IInterface; D: Integer); inline; forward;

procedure MutualA(I: IInterface; D: Integer); inline;
begin
  Writeln('  in MutualA ', I <> nil, ' ', D);
  if D > 0 then MutualB(I, D - 1);
end;

procedure MutualB(I: IInterface; D: Integer); inline;
begin
  Writeln('  in MutualB ', I <> nil, ' ', D);
  if D > 0 then MutualA(I, D - 1);
end;

{$INLINE OFF}
procedure GenInOffRoutine(const A: IInterface);
  procedure InnerInOff(I: IInterface); inline;
  begin
    Writeln('  in InnerInOff ', I <> nil);
  end;
  {$INLINE ON}
  procedure InnerOnInOff(I: IInterface); inline;
  begin
    Writeln('  in InnerOnInOff ', I <> nil);
  end;
  {$INLINE OFF}
var
  B: TGenBox<Integer>;
begin
  Writeln('GenInOffRoutine');
  B := TGenBox<Integer>.Create;
  Writeln(' TUtil.GenI in OFF routine'); TUtil.GenI<Integer>(A); Writeln(' after');
  Writeln(' B.TakeI in OFF routine'); B.TakeI(A); Writeln(' after');
  Writeln(' InnerInOff'); InnerInOff(A); Writeln(' after');
  Writeln(' InnerOnInOff'); InnerOnInOff(A); Writeln(' after');
  B.Free;
end;
{$INLINE ON}

procedure TestGenericRoutines(const A: IInterface);
var
  MI: TMethI;
  MV: TMethV;
  MR: TMethR;
  V: Variant;
  R: TRec;
begin
  Writeln('GenericRoutines');
  V := A;
  R.N := 3; R.I := A;
  TUtil.EarlyCaller(A);
  Writeln(' TUtil.GenI after'); TUtil.GenI<Integer>(A); Writeln(' after');
  Writeln(' TUtil.GenT after'); TUtil.GenT<IInterface>(A); Writeln(' after');
  MI := TUtil.GenWriteT<IInterface>;
  Writeln(' TUtil.GenWriteT direct (A)'); TUtil.GenWriteT<IInterface>(A); Writeln(' after');
  Writeln(' TUtil.GenWriteT via MI (A)'); MI(A); Writeln(' after');
  Writeln(' TUtil.GenWriteT direct (NewI)'); TUtil.GenWriteT<IInterface>(NewI('GW')); Writeln(' after');
  MI := TUtil.GenAddr<Integer>;
  Writeln(' TUtil.GenAddr<Integer> direct'); TUtil.GenAddr<Integer>(A); Writeln(' after');
  Writeln(' TUtil.GenAddr<Integer> via MI'); MI(A); Writeln(' after');
  Writeln(' TUtil.GenAddr<string> direct'); TUtil.GenAddr<string>(A); Writeln(' after');
  MI := TUtil.GenAddrT<IInterface>;
  Writeln(' TUtil.GenAddrT direct'); TUtil.GenAddrT<IInterface>(A); Writeln(' after');
  Writeln(' TUtil.GenAddrT via MI'); MI(A); Writeln(' after');
  MV := TUtil.GenV<Integer>;
  Writeln(' TUtil.GenV(V) direct'); TUtil.GenV<Integer>(V); Writeln(' after');
  Writeln(' TUtil.GenV(V) via MV'); MV(V); Writeln(' after');
  Writeln(' TUtil.GenV(MakeV) direct'); TUtil.GenV<Integer>(MakeV(A)); Writeln(' after');
  MR := TUtil.GenR<Integer>;
  Writeln(' TUtil.GenR(R) direct'); TUtil.GenR<Integer>(R); Writeln(' after');
  Writeln(' TUtil.GenR(R) via MR'); MR(R); Writeln(' after');
  Writeln(' TUtil.GenR(MakeR) direct'); TUtil.GenR<Integer>(MakeR(A)); Writeln(' after');
  Writeln(' TUtil.GenRec'); TUtil.GenRec<Integer>(A, 1); Writeln(' after');
  MI := TUUtil.UGenI<Integer>;
  Writeln(' TUUtil.UGenI direct'); TUUtil.UGenI<Integer>(A); Writeln(' after');
  Writeln(' TUUtil.UGenI via MI'); MI(A); Writeln(' after');
  MI := TUUtil.UGenT<IInterface>;
  Writeln(' TUUtil.UGenT direct'); TUUtil.UGenT<IInterface>(A); Writeln(' after');
  Writeln(' TUUtil.UGenT via MI'); MI(A); Writeln(' after');
  Writeln(' TUUtil.UGenWriteT'); TUUtil.UGenWriteT<IInterface>(A); Writeln(' after');
  V := Unassigned;
  R.I := nil;
end;

procedure TestGenericTypes(const A: IInterface);
var
  B: TGenBox<Integer>;
  UB: TUGenBox<IInterface>;
  S: IShow;
  GR: TGenRec<Integer>;
  UGR: TUGenRec<IInterface>;
  MI: TMethI;
  MV: TMethV;
  MR: TMethR;
  MS: TMethS;
  V: Variant;
  R: TRec;
  Str: string;
begin
  Writeln('GenericTypes');
  V := A;
  R.N := 3; R.I := A;
  Str := MakeS('gs');

  B := TGenBox<Integer>.Create;
  S := B;
  B.EarlyCaller(A);
  Writeln(' B.EarlyI after'); B.EarlyI(A); Writeln(' after');
  Writeln(' B.PI := A after'); B.PI := A; Writeln(' after');
  Writeln(' B.PB[A]'); Writeln(B.PB[A]); Writeln(' after');
  MI := B.TakeI;
  Writeln(' B.TakeI direct'); B.TakeI(A); Writeln(' after');
  Writeln(' B.TakeI via MI'); MI(A); Writeln(' after');
  Writeln(' B.Show direct'); B.Show(A); Writeln(' after');
  Writeln(' S.Show via intf'); S.Show(A); Writeln(' after');
  MV := B.TakeV;
  Writeln(' B.TakeV(V) direct'); B.TakeV(V); Writeln(' after');
  Writeln(' B.TakeV(V) via MV'); MV(V); Writeln(' after');
  Writeln(' B.TakeV(MakeV) direct'); B.TakeV(MakeV(A)); Writeln(' after');
  Writeln(' B.TakeV(MakeV) via MV'); MV(MakeV(A)); Writeln(' after');
  MR := B.TakeR;
  Writeln(' B.TakeR(R) direct'); B.TakeR(R); Writeln(' after');
  Writeln(' B.TakeR(R) via MR'); MR(R); Writeln(' after');
  Writeln(' B.TakeR(MakeR) direct'); B.TakeR(MakeR(A)); Writeln(' after');
  Writeln(' B.TakeR(MakeR) via MR'); MR(MakeR(A)); Writeln(' after');
  MR := B.WriteR;
  Writeln(' B.WriteR(R) direct'); B.WriteR(R); Writeln(' after ', R.N);
  Writeln(' B.WriteR(R) via MR'); MR(R); Writeln(' after ', R.N);
  Writeln(' B.WriteR(MakeR) direct'); B.WriteR(MakeR(A)); Writeln(' after');
  MS := B.TakeS;
  Writeln(' B.TakeS(Str) direct'); B.TakeS(Str); Writeln(' after');
  Writeln(' B.TakeS(Str) via MS'); MS(Str); Writeln(' after');
  MS := B.WriteS;
  Writeln(' B.WriteS(Str) direct'); B.WriteS(Str); Writeln(' after');
  Writeln(' B.WriteS(Str) via MS'); MS(Str); Writeln(' after');
  Writeln(' B.GM<string>(A)'); B.GM<string>(A); Writeln(' after');
  S := nil;

  UB := TUGenBox<IInterface>.Create;
  S := UB;
  UB.EarlyCaller(A, A);
  Writeln(' UB.EarlyI after'); UB.EarlyI(A); Writeln(' after');
  MI := UB.TakeI;
  Writeln(' UB.TakeI direct'); UB.TakeI(A); Writeln(' after');
  Writeln(' UB.TakeI via MI'); MI(A); Writeln(' after');
  MI := UB.TakeT;
  Writeln(' UB.TakeT direct'); UB.TakeT(A); Writeln(' after');
  Writeln(' UB.TakeT via MI'); MI(A); Writeln(' after');
  Writeln(' UB.WriteI'); UB.WriteI(A); Writeln(' after');
  Writeln(' UB.WriteT'); UB.WriteT(A); Writeln(' after');
  Writeln(' UB.Show direct'); UB.Show(A); Writeln(' after');
  Writeln(' S.Show via intf'); S.Show(A); Writeln(' after');
  Writeln(' UB.PI := A'); UB.PI := A; Writeln(' after');
  Writeln(' UB.PB[A]'); Writeln(UB.PB[A]); Writeln(' after');
  Writeln(' UB.GM<Integer>(A)'); UB.GM<Integer>(A); Writeln(' after');
  S := nil;

  GR.F := 1;
  MI := GR.TakeI;
  Writeln(' GR.TakeI direct'); GR.TakeI(A); Writeln(' after');
  Writeln(' GR.TakeI via MI'); MI(A); Writeln(' after');
  MR := GR.TakeR;
  Writeln(' GR.TakeR(R) direct'); GR.TakeR(R); Writeln(' after');
  Writeln(' GR.TakeR(R) via MR'); MR(R); Writeln(' after');
  Writeln(' GR.GM<Integer>(A)'); GR.GM<Integer>(A); Writeln(' after');

  UGR.F := 1;
  MI := UGR.TakeI;
  Writeln(' UGR.TakeI direct'); UGR.TakeI(A); Writeln(' after');
  Writeln(' UGR.TakeI via MI'); MI(A); Writeln(' after');
  Writeln(' UGR.TakeT'); UGR.TakeT(A); Writeln(' after');
  Writeln(' UGR.WriteT'); UGR.WriteT(A); Writeln(' after');
  Writeln(' UGR.PI := A'); UGR.PI := A; Writeln(' after');

  V := Unassigned;
  R.I := nil;
end;

procedure TestOldObjects(const A: IInterface);
var
  O: TOldObj;
  PO: ^TOldObj;
  UO: TUOldObj;
  US: TUOldSub;
  MI: TMethI;
  MV: TMethV;
  MR: TMethR;
  MS: TMethS;
  MM: TMethM;
  V: Variant;
  R: TRec;
  M: TM;
  Str: string;
begin
  Writeln('OldObjects');
  V := A;
  R.N := 3; R.I := A;
  M.N := 4;
  Str := MakeS('os');

  O.Init;
  O.EarlyCaller(A);
  MI := O.TakeI;
  Writeln(' O.TakeI direct'); O.TakeI(A); Writeln(' after');
  Writeln(' O.TakeI via MI'); MI(A); Writeln(' after');
  PO := @O;
  Writeln(' PO^.TakeI'); PO^.TakeI(A); Writeln(' after');
  O.CallSelf(A);
  with O do begin Writeln(' with O TakeI'); TakeI(A); Writeln(' after'); end;
  MI := O.WriteI;
  Writeln(' O.WriteI direct (A)'); O.WriteI(A); Writeln(' after');
  Writeln(' O.WriteI via MI (A)'); MI(A); Writeln(' after');
  Writeln(' O.WriteI direct (NewI)'); O.WriteI(NewI('OW')); Writeln(' after');
  MV := O.TakeV;
  Writeln(' O.TakeV(V) direct'); O.TakeV(V); Writeln(' after');
  Writeln(' O.TakeV(V) via MV'); MV(V); Writeln(' after');
  Writeln(' O.TakeV(MakeV) direct'); O.TakeV(MakeV(A)); Writeln(' after');
  Writeln(' O.WriteV(MakeV) direct'); O.WriteV(MakeV(A)); Writeln(' after');
  MR := O.TakeR;
  Writeln(' O.TakeR(R) direct'); O.TakeR(R); Writeln(' after');
  Writeln(' O.TakeR(R) via MR'); MR(R); Writeln(' after');
  Writeln(' O.TakeR(MakeR) direct'); O.TakeR(MakeR(A)); Writeln(' after');
  Writeln(' O.WriteR(MakeR) direct'); O.WriteR(MakeR(A)); Writeln(' after');
  MS := O.TakeS;
  Writeln(' O.TakeS(Str) direct'); O.TakeS(Str); Writeln(' after');
  Writeln(' O.TakeS(Str) via MS'); MS(Str); Writeln(' after');
  MM := O.TakeM;
  Writeln(' O.TakeM(M) direct'); O.TakeM(M); Writeln(' after');
  Writeln(' O.TakeM(M) via MM'); MM(M); Writeln(' after');

  UO.Init;
  UO.EarlyCaller(A);
  MI := UO.TakeI;
  Writeln(' UO.TakeI direct'); UO.TakeI(A); Writeln(' after');
  Writeln(' UO.TakeI via MI'); MI(A); Writeln(' after');
  Writeln(' UO.WriteI'); UO.WriteI(A); Writeln(' after');
  Writeln(' UO.TakeV(V)'); UO.TakeV(V); Writeln(' after');
  Writeln(' UO.TakeR(R)'); UO.TakeR(R); Writeln(' after');
  Writeln(' UO.TakeS(Str)'); UO.TakeS(Str); Writeln(' after');
  Writeln(' UO.TakeM(M)'); UO.TakeM(M); Writeln(' after');
  Writeln(' UO.DeclOff(A)'); UO.DeclOff(A); Writeln(' after');
  Writeln(' UO.ImplOff(A)'); UO.ImplOff(A); Writeln(' after');
  US.Init;
  US.CallInh(A);
  Writeln(' US.TakeI'); US.TakeI(A); Writeln(' after');

  V := Unassigned;
  R.I := nil;
end;

procedure TestNested(const A: IInterface);
  procedure FwdI(I: IInterface); inline; forward;
  procedure FwdWriteI(I: IInterface); inline; forward;
  procedure FwdVRS(I: IInterface; V: Variant; R: TRec; S: string); inline; forward;
  procedure FwdAnon(I: IInterface); inline; forward;

  procedure CallEarly(const X: IInterface; const S: string);
  var
    LV: Variant;
    LR: TRec;
  begin
    LV := X;
    LR.N := 3; LR.I := X;
    Writeln(' FwdI before body'); FwdI(X); Writeln(' after');
    Writeln(' FwdWriteI before body'); FwdWriteI(X); Writeln(' after');
    Writeln(' FwdVRS before body'); FwdVRS(X, LV, LR, S); Writeln(' after');
    Writeln(' FwdAnon before body'); FwdAnon(X); Writeln(' after');
    LV := Unassigned;
    LR.I := nil;
  end;

  procedure FwdI(I: IInterface); inline;
  begin
    Writeln('  in FwdI ', I <> nil);
  end;

  procedure FwdWriteI(I: IInterface); inline;
  begin
    Writeln('  in FwdWriteI ', I <> nil);
    I := nil;
    Writeln('  in FwdWriteI wrote');
  end;

  procedure FwdVRS(I: IInterface; V: Variant; R: TRec; S: string); inline;
  begin
    Writeln('  in FwdVRS ', I <> nil, ' ', TVarData(V).VType, ' ', R.N, ' ', StringRefCount(S));
  end;

  procedure FwdAnon(I: IInterface); inline;
  var
    P: TProc;
  begin
    P := procedure begin Writeln('   in FwdAnon ', I <> nil); end;
    P();
  end;

  procedure InnerOnly(I: IInterface; M: TM); inline;
  begin
    Writeln('  in InnerOnly ', I <> nil, ' ', M.N);
  end;

  procedure InnerRec(I: IInterface; D: Integer); inline;
  begin
    Writeln('  in InnerRec ', I <> nil, ' ', D);
    if D > 0 then InnerRec(I, D - 1);
  end;

  {$INLINE OFF}
  procedure InnerOff(I: IInterface); inline;
  begin
    Writeln('  in InnerOff ', I <> nil);
  end;
  {$INLINE ON}

var
  V: Variant;
  R: TRec;
  M: TM;
  S: string;
  W: TWithNested;
begin
  Writeln('Nested');
  V := A;
  R.N := 3; R.I := A;
  M.N := 4;
  S := MakeS('ns');
  CallEarly(A, S);
  Writeln(' FwdI after body'); FwdI(A); Writeln(' after');
  Writeln(' FwdWriteI after body (A)'); FwdWriteI(A); Writeln(' after');
  Writeln(' FwdWriteI after body (NewI)'); FwdWriteI(NewI('NW')); Writeln(' after');
  Writeln(' FwdVRS after body'); FwdVRS(A, V, R, S); Writeln(' after');
  Writeln(' FwdAnon after body'); FwdAnon(A); Writeln(' after');
  Writeln(' InnerOnly'); InnerOnly(A, M); Writeln(' after');
  Writeln(' InnerRec'); InnerRec(A, 1); Writeln(' after');
  Writeln(' InnerOff'); InnerOff(A); Writeln(' after');
  W := TWithNested.Create;
  W.RunNested(A);
  W.Free;
  V := Unassigned;
  R.I := nil;
end;

procedure TestNestedAndAnonDeclaring(const A: IInterface);
var
  PI: TProcI;
  PV: TProcV;
  PR: TProcR;
  PM: TProcM;
  PS: TProcS;
  V: Variant;
  R: TRec;
  M: TM;
  S: string;
begin
  Writeln('DeclaringNestedOrAnon');
  V := A;
  R.N := 3; R.I := A;
  M.N := 4;
  S := MakeS('as');

  PI := OuterWithUnusedNested;
  Writeln(' OuterWithUnusedNested direct'); OuterWithUnusedNested(A); Writeln(' after');
  Writeln(' OuterWithUnusedNested via PI'); PI(A); Writeln(' after');

  PI := OuterWithAnonNonCap;
  Writeln(' OuterWithAnonNonCap direct'); OuterWithAnonNonCap(A); Writeln(' after');
  Writeln(' OuterWithAnonNonCap via PI'); PI(A); Writeln(' after');

  PI := OuterWithAnonCapLocal;
  Writeln(' OuterWithAnonCapLocal direct'); OuterWithAnonCapLocal(A); Writeln(' after');
  Writeln(' OuterWithAnonCapLocal via PI'); PI(A); Writeln(' after');

  Writeln(' AnonNonCapIWrite direct'); AnonNonCapIWrite(A); Writeln(' after');

  CallAnonCapEarly(A);
  Writeln(' AnonCapEarly after body'); AnonCapEarly(A); Writeln(' after');

  PI := AnonCapWriteI;
  Writeln(' AnonCapWriteI direct (A)'); AnonCapWriteI(A); Writeln(' after');
  Writeln(' AnonCapWriteI via PI (A)'); PI(A); Writeln(' after');
  Writeln(' AnonCapWriteI direct (NewI)'); AnonCapWriteI(NewI('AW')); Writeln(' after');
  Writeln(' AnonCapIOuterWrite direct'); AnonCapIOuterWrite(A); Writeln(' after');

  PV := AnonCapV;
  Writeln(' AnonCapV(V) direct'); AnonCapV(V); Writeln(' after');
  Writeln(' AnonCapV(V) via PV'); PV(V); Writeln(' after');
  Writeln(' AnonCapV(MakeV) direct'); AnonCapV(MakeV(A)); Writeln(' after');
  Writeln(' AnonCapWriteV(V) direct'); AnonCapWriteV(V); Writeln(' after');
  Writeln(' AnonCapWriteV(MakeV) direct'); AnonCapWriteV(MakeV(A)); Writeln(' after');

  PR := AnonCapR;
  Writeln(' AnonCapR(R) direct'); AnonCapR(R); Writeln(' after');
  Writeln(' AnonCapR(R) via PR'); PR(R); Writeln(' after');
  Writeln(' AnonCapR(MakeR) direct'); AnonCapR(MakeR(A)); Writeln(' after');
  Writeln(' AnonCapWriteR(R) direct'); AnonCapWriteR(R); Writeln(' after');
  Writeln(' AnonCapWriteR(MakeR) direct'); AnonCapWriteR(MakeR(A)); Writeln(' after');

  PM := AnonCapM;
  Writeln(' AnonCapM(M) direct'); AnonCapM(M); Writeln(' after');
  Writeln(' AnonCapM(M) via PM'); PM(M); Writeln(' after');

  PS := AnonCapS;
  Writeln(' AnonCapS(S) direct'); AnonCapS(S); Writeln(' after');
  Writeln(' AnonCapS(S) via PS'); PS(S); Writeln(' after');
  Writeln(' AnonCapWriteS(MakeS) direct'); AnonCapWriteS(MakeS('z')); Writeln(' after');

  CallUnitAnons(A);

  Writeln(' TopRec'); TopRec(A, 1); Writeln(' after');
  Writeln(' URec'); URec(A, 1); Writeln(' after');
  Writeln(' MutualA'); MutualA(A, 2); Writeln(' after');

  V := Unassigned;
  R.I := nil;
end;

procedure Run;
var
  A: IInterface;
begin
  A := NewI('A');
  TestGenericRoutines(A);
  TestGenericTypes(A);
  TestOldObjects(A);
  TestNested(A);
  TestNestedAndAnonDeclaring(A);
  GenInOffRoutine(A);
  A := nil;
  Writeln('end');
end;

begin
  Run;
end.

(* Libraries: InlineGenericAndNestedCopiesA *)

(* Output:
    addref A 1
GenericRoutines
    addref A 2
    addref A 3
 TUtil.GenI before body
    addref A 4
  in GenI TRUE 4
    release A 3
 after
 TUtil.GenT before body
    addref A 4
    addref A 5
  in GenT
    release A 4
    release A 3
 after
 TUtil.GenI after
  in GenI TRUE 4
 after
 TUtil.GenT after
    addref A 4
  in GenT
    release A 3
 after
 TUtil.GenWriteT direct (A)
    addref A 4
  in GenWriteT
    release A 3
  in GenWriteT wrote
 after
 TUtil.GenWriteT via MI (A)
    addref A 4
  in GenWriteT
    release A 3
  in GenWriteT wrote
 after
 TUtil.GenWriteT direct (NewI)
    addref GW 1
  in GenWriteT
    release GW 0
    GW freed
  in GenWriteT wrote
 after
 TUtil.GenAddr<Integer> direct
  in GenAddr TRUE 4
 after
 TUtil.GenAddr<Integer> via MI
    addref A 4
  in GenAddr TRUE 4
    release A 3
 after
 TUtil.GenAddr<string> direct
  in GenAddr TRUE 8
 after
 TUtil.GenAddrT direct
    addref A 4
  in GenAddrT
    release A 3
 after
 TUtil.GenAddrT via MI
    addref A 4
    addref A 5
  in GenAddrT
    release A 4
    release A 3
 after
 TUtil.GenV(V) direct
    addref A 4
  in GenV 13 4
    release A 3
 after
 TUtil.GenV(V) via MV
    addref A 4
  in GenV 13 4
    release A 3
 after
 TUtil.GenV(MakeV) direct
    addref A 4
  in GenV 13 4
    release A 3
 after
 TUtil.GenR(R) direct
  in GenR 3 4
 after
 TUtil.GenR(R) via MR
    addref A 4
  in GenR 3 4
    release A 3
 after
 TUtil.GenR(MakeR) direct
    addref A 4
  in GenR 1 4
    release A 3
 after
 TUtil.GenRec
  in GenRec TRUE 1
    addref A 4
  in GenRec TRUE 0
    release A 3
 after
 TUUtil.UGenI direct
  in UGenI TRUE 4
 after
 TUUtil.UGenI via MI
    addref A 4
  in UGenI TRUE 4
    release A 3
 after
 TUUtil.UGenT direct
    addref A 4
  in UGenT
    release A 3
 after
 TUUtil.UGenT via MI
    addref A 4
    addref A 5
  in UGenT
    release A 4
    release A 3
 after
 TUUtil.UGenWriteT
    addref A 4
  in UGenWriteT
    release A 3
  in UGenWriteT wrote
 after
    release A 2
    release A 1
GenericTypes
    addref A 2
    addref A 3
 GenBox.EarlyI before body
    addref A 4
  in GenBox.EarlyI TRUE
    release A 3
 after
 GenBox.PI before body
    addref A 4
  in GenBox.SetPI TRUE
    release A 3
 after
 B.EarlyI after
  in GenBox.EarlyI TRUE
 after
 B.PI := A after
  in GenBox.SetPI TRUE
 after
 B.PB[A]
TRUE
 after
 B.TakeI direct
  in GenBox.TakeI TRUE
 after
 B.TakeI via MI
    addref A 4
  in GenBox.TakeI TRUE
    release A 3
 after
 B.Show direct
  in GenBox.Show TRUE
 after
 S.Show via intf
    addref A 4
  in GenBox.Show TRUE
    release A 3
 after
 B.TakeV(V) direct
    addref A 4
  in GenBox.TakeV 13
    release A 3
 after
 B.TakeV(V) via MV
    addref A 4
  in GenBox.TakeV 13
    release A 3
 after
 B.TakeV(MakeV) direct
    addref A 4
  in GenBox.TakeV 13
    release A 3
 after
 B.TakeV(MakeV) via MV
    addref A 4
    addref A 5
  in GenBox.TakeV 13
    release A 4
 after
 B.TakeR(R) direct
  in GenBox.TakeR 3
 after
 B.TakeR(R) via MR
    addref A 5
  in GenBox.TakeR 3
    release A 4
 after
 B.TakeR(MakeR) direct
    addref A 5
  in GenBox.TakeR 1
    release A 4
 after
 B.TakeR(MakeR) via MR
    addref A 5
    addref A 6
  in GenBox.TakeR 1
    release A 5
 after
 B.WriteR(R) direct
    addref A 6
  in GenBox.WriteR 5
    release A 5
 after 3
 B.WriteR(R) via MR
    addref A 6
  in GenBox.WriteR 5
    release A 5
 after 3
 B.WriteR(MakeR) direct
    addref A 6
  in GenBox.WriteR 5
    release A 5
 after
 B.TakeS(Str) direct
  in GenBox.TakeS 1
 after
 B.TakeS(Str) via MS
  in GenBox.TakeS 2
 after
 B.WriteS(Str) direct
  in GenBox.WriteS 2
  in GenBox.WriteS wrote 1
 after
 B.WriteS(Str) via MS
  in GenBox.WriteS 2
  in GenBox.WriteS wrote 1
 after
 B.GM<string>(A)
    addref A 6
  in GenBox.GM TRUE 8
    release A 5
 after
 UGenBox.EarlyI before body
    addref A 6
  in UGenBox.EarlyI TRUE
    release A 5
 after
 UB.EarlyI after
  in UGenBox.EarlyI TRUE
 after
 UB.TakeI direct
  in UGenBox.TakeI TRUE
 after
 UB.TakeI via MI
    addref A 6
  in UGenBox.TakeI TRUE
    release A 5
 after
 UB.TakeT direct
    addref A 6
  in UGenBox.TakeT
    release A 5
 after
 UB.TakeT via MI
    addref A 6
    addref A 7
  in UGenBox.TakeT
    release A 6
    release A 5
 after
 UB.WriteI
    addref A 6
  in UGenBox.WriteI TRUE
    release A 5
  in UGenBox.WriteI wrote
 after
 UB.WriteT
    addref A 6
  in UGenBox.WriteT
    release A 5
  in UGenBox.WriteT wrote
 after
 UB.Show direct
  in UGenBox.Show TRUE
 after
 S.Show via intf
    addref A 6
  in UGenBox.Show TRUE
    release A 5
 after
 UB.PI := A
  in UGenBox.SetPI TRUE
 after
 UB.PB[A]
TRUE
 after
 UB.GM<Integer>(A)
    addref A 6
  in UGenBox.GM TRUE 4
    release A 5
 after
 GR.TakeI direct
  in GenRec.TakeI TRUE
 after
 GR.TakeI via MI
    addref A 6
  in GenRec.TakeI TRUE
    release A 5
 after
 GR.TakeR(R) direct
  in GenRec.TakeR 3
 after
 GR.TakeR(R) via MR
    addref A 6
  in GenRec.TakeR 3
    release A 5
 after
 GR.GM<Integer>(A)
    addref A 6
  in GenRec.GM TRUE 4
    release A 5
 after
 UGR.TakeI direct
  in UGenRec.TakeI TRUE
 after
 UGR.TakeI via MI
    addref A 6
  in UGenRec.TakeI TRUE
    release A 5
 after
 UGR.TakeT
    addref A 6
  in UGenRec.TakeT
    release A 5
 after
 UGR.WriteT
    addref A 6
  in UGenRec.WriteT
    release A 5
  in UGenRec.WriteT wrote
 after
 UGR.PI := A
  in UGenRec.SetPI TRUE
 after
    release A 4
    release A 3
    release A 2
    release A 1
    init
OldObjects
    addref A 2
    addref A 3
 OldObj.TakeI before body
    addref A 4
  in OldObj.TakeI TRUE
    release A 3
 after
 O.TakeI direct
  in OldObj.TakeI TRUE
 after
 O.TakeI via MI
    addref A 4
  in OldObj.TakeI TRUE
    release A 3
 after
 PO^.TakeI
  in OldObj.TakeI TRUE
 after
 OldObj Self.TakeI
  in OldObj.TakeI TRUE
 after
 with O TakeI
  in OldObj.TakeI TRUE
 after
 O.WriteI direct (A)
    addref A 4
  in OldObj.WriteI TRUE
    release A 3
  in OldObj.WriteI wrote
 after
 O.WriteI via MI (A)
    addref A 4
  in OldObj.WriteI TRUE
    release A 3
  in OldObj.WriteI wrote
 after
 O.WriteI direct (NewI)
    addref OW 1
  in OldObj.WriteI TRUE
    release OW 0
    OW freed
  in OldObj.WriteI wrote
 after
 O.TakeV(V) direct
    addref A 4
  in OldObj.TakeV 13
    release A 3
 after
 O.TakeV(V) via MV
    addref A 4
  in OldObj.TakeV 13
    release A 3
 after
 O.TakeV(MakeV) direct
    addref A 4
  in OldObj.TakeV 13
    release A 3
 after
 O.WriteV(MakeV) direct
    addref A 4
    release A 3
  in OldObj.WriteV
 after
 O.TakeR(R) direct
    addref A 4
  in OldObj.TakeR 3
    release A 3
 after
 O.TakeR(R) via MR
    addref A 4
  in OldObj.TakeR 3
    release A 3
 after
 O.TakeR(MakeR) direct
    addref A 4
  in OldObj.TakeR 1
    release A 3
 after
 O.WriteR(MakeR) direct
    addref A 4
  in OldObj.WriteR 5
    release A 3
 after
 O.TakeS(Str) direct
  in OldObj.TakeS 1
 after
 O.TakeS(Str) via MS
  in OldObj.TakeS 2
 after
 O.TakeM(M) direct
    init
    assign 4
  in OldObj.TakeM 4
    final 4
 after
 O.TakeM(M) via MM
    init
    assign 4
  in OldObj.TakeM 4
    final 4
 after
 UOldObj.TakeI before body
    addref A 4
  in UOldObj.TakeI TRUE
    release A 3
 after
 UO.TakeI direct
  in UOldObj.TakeI TRUE
 after
 UO.TakeI via MI
    addref A 4
  in UOldObj.TakeI TRUE
    release A 3
 after
 UO.WriteI
    addref A 4
  in UOldObj.WriteI TRUE
    release A 3
  in UOldObj.WriteI wrote
 after
 UO.TakeV(V)
    addref A 4
  in UOldObj.TakeV 13
    release A 3
 after
 UO.TakeR(R)
    addref A 4
  in UOldObj.TakeR 3
    release A 3
 after
 UO.TakeS(Str)
  in UOldObj.TakeS 1
 after
 UO.TakeM(M)
    init
    assign 4
  in UOldObj.TakeM 4
    final 4
 after
 UO.DeclOff(A)
  in UOldObj.DeclOff TRUE
 after
 UO.ImplOff(A)
    addref A 4
  in UOldObj.ImplOff TRUE
    release A 3
 after
 UOldSub inherited TakeI
  in UOldObj.TakeI TRUE
 after
 US.TakeI
  in UOldObj.TakeI TRUE
 after
    release A 2
    release A 1
    final 4
    init
Nested
    addref A 2
    addref A 3
    addref A 4
    addref A 5
 FwdI before body
    addref A 6
  in FwdI TRUE
    release A 5
 after
 FwdWriteI before body
    addref A 6
  in FwdWriteI TRUE
    release A 5
  in FwdWriteI wrote
 after
 FwdVRS before body
    addref A 6
    addref A 7
    addref A 8
  in FwdVRS TRUE 13 3 2
    release A 7
    release A 6
    release A 5
 after
 FwdAnon before body
    addref A 6
    addref A 7
   in FwdAnon TRUE
    release A 6
    release A 5
 after
    release A 4
    release A 3
 FwdI after body
  in FwdI TRUE
 after
 FwdWriteI after body (A)
    addref A 4
  in FwdWriteI TRUE
    release A 3
  in FwdWriteI wrote
 after
 FwdWriteI after body (NewI)
    addref NW 1
  in FwdWriteI TRUE
    release NW 0
    NW freed
  in FwdWriteI wrote
 after
 FwdVRS after body
    addref A 4
    addref A 5
  in FwdVRS TRUE 13 3 1
    release A 4
    release A 3
 after
 FwdAnon after body
    addref A 4
   in FwdAnon TRUE
    release A 3
 after
 InnerOnly
    init
    assign 4
  in InnerOnly TRUE 4
    final 4
 after
 InnerRec
  in InnerRec TRUE 1
    addref A 4
  in InnerRec TRUE 0
    release A 3
 after
 InnerOff
  in InnerOff TRUE
 after
 Meth.Inner before body
    addref A 4
  in Meth.Inner TRUE
    release A 3
 after
 Meth.Inner after body
  in Meth.Inner TRUE
 after
    release A 2
    release A 1
    final 4
    init
DeclaringNestedOrAnon
    addref A 2
    addref A 3
 OuterWithUnusedNested direct
  in OuterWithUnusedNested TRUE
 after
 OuterWithUnusedNested via PI
    addref A 4
  in OuterWithUnusedNested TRUE
    release A 3
 after
 OuterWithAnonNonCap direct
  in OuterWithAnonNonCap TRUE
   in Anon
 after
 OuterWithAnonNonCap via PI
    addref A 4
  in OuterWithAnonNonCap TRUE
   in Anon
    release A 3
 after
 OuterWithAnonCapLocal direct
  in OuterWithAnonCapLocal TRUE
   in Anon 2
 after
 OuterWithAnonCapLocal via PI
    addref A 4
  in OuterWithAnonCapLocal TRUE
   in Anon 2
    release A 3
 after
 AnonNonCapIWrite direct
    addref A 4
  in AnonNonCapIWrite TRUE
    release A 3
   in Anon 5
 after
 AnonCapEarly before body
    addref A 4
    addref A 5
  in AnonCapEarly TRUE
   in Anon TRUE
    release A 4
    release A 3
 after
 AnonCapEarly after body
    addref A 4
  in AnonCapEarly TRUE
   in Anon TRUE
    release A 3
 after
 AnonCapWriteI direct (A)
    addref A 4
  in AnonCapWriteI TRUE
   in Anon TRUE
    release A 3
  after P FALSE
 after
 AnonCapWriteI via PI (A)
    addref A 4
    addref A 5
  in AnonCapWriteI TRUE
   in Anon TRUE
    release A 4
  after P FALSE
    release A 3
 after
 AnonCapWriteI direct (NewI)
    addref AW 1
    addref AW 2
  in AnonCapWriteI TRUE
   in Anon TRUE
    release AW 1
  after P FALSE
    release AW 0
    AW freed
 after
 AnonCapIOuterWrite direct
    addref A 4
   in Anon TRUE
    release A 3
   in Anon FALSE
 after
 AnonCapV(V) direct
    addref A 4
   in Anon V 13
    release A 3
 after
 AnonCapV(V) via PV
    addref A 4
    addref A 5
   in Anon V 13
    release A 4
    release A 3
 after
 AnonCapV(MakeV) direct
    addref A 4
    addref A 5
   in Anon V 13
    release A 4
    release A 3
 after
 AnonCapWriteV(V) direct
    addref A 4
   in Anon WV 13
    release A 3
 after
 AnonCapWriteV(MakeV) direct
    addref A 4
    addref A 5
   in Anon WV 13
    release A 4
    release A 3
 after
 AnonCapR(R) direct
    addref A 4
   in Anon R 3
    release A 3
 after
 AnonCapR(R) via PR
    addref A 4
    addref A 5
   in Anon R 3
    release A 4
    release A 3
 after
 AnonCapR(MakeR) direct
    addref A 4
    addref A 5
   in Anon R 1
    release A 4
    release A 3
 after
 AnonCapWriteR(R) direct
    addref A 4
   in Anon WR 3
    release A 3
 after
 AnonCapWriteR(MakeR) direct
    addref A 4
    addref A 5
   in Anon WR 1
    release A 4
    release A 3
 after
 AnonCapM(M) direct
    init
    assign 4
   in Anon M 4
    final 4
 after
 AnonCapM(M) via PM
    init
    assign 4
    init
    assign 4
   in Anon M 4
    final 4
    final 4
 after
 AnonCapS(S) direct
   in Anon S 2
 after
 AnonCapS(S) via PS
   in Anon S 3
 after
 AnonCapWriteS(MakeS) direct
   in Anon WS 2
 after
    init
    addref A 4
    addref A 5
 UAnonCapI direct
    addref A 6
   in UAnonCapI TRUE
    release A 5
 after
 UAnonCapI via PI
    addref A 6
    addref A 7
   in UAnonCapI TRUE
    release A 6
    release A 5
 after
 UAnonCapV(V) direct
    addref A 6
   in UAnonCapV 13
    release A 5
 after
 UAnonCapV(V) via PV
    addref A 6
    addref A 7
   in UAnonCapV 13
    release A 6
    release A 5
 after
 UAnonCapR(R) direct
    addref A 6
   in UAnonCapR 3
    release A 5
 after
 UAnonCapR(R) via PR
    addref A 6
    addref A 7
   in UAnonCapR 3
    release A 6
    release A 5
 after
 UAnonCapM(M) direct
    init
    assign 4
   in UAnonCapM 4
    final 4
 after
 UAnonCapM(M) via PM
    init
    assign 4
    init
    assign 4
   in UAnonCapM 4
    final 4
    final 4
 after
    release A 4
    release A 3
    final 4
 TopRec
  in TopRec TRUE 1
    addref A 4
  in TopRec TRUE 0
    release A 3
 after
 URec
  in URec TRUE 1
    addref A 4
  in URec TRUE 0
    release A 3
 after
 MutualA
  in MutualA TRUE 2
    addref A 4
  in MutualB TRUE 1
  in MutualA TRUE 0
    release A 3
 after
    release A 2
    release A 1
    final 4
GenInOffRoutine
 TUtil.GenI in OFF routine
    addref A 2
  in GenI TRUE 4
    release A 1
 after
 B.TakeI in OFF routine
    addref A 2
  in GenBox.TakeI TRUE
    release A 1
 after
 InnerInOff
    addref A 2
  in InnerInOff TRUE
    release A 1
 after
 InnerOnInOff
    addref A 2
  in InnerOnInOff TRUE
    release A 1
 after
    release A 0
    A freed
end
*)
