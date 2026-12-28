program InlineValueParameterCounts;
{ An inline routine's value parameters counted as dcc64 37.0 counts them where it expands the routine (TO-DO-PAS "Native
  Pascal: Inline Routines Expanded Where dcc64 Expands Them"): an interface value parameter the routine names but never
  writes is read in place, not held (one it writes is copied), a variant place given to a variant value parameter is
  copied and released when the statement ends, a variant made for the call (a conversion's, a call's result) is the
  parameter itself, a record is copied as a call copies it, and a call's result given to a parameter the routine never
  names is kept until the routine's end. A parameter the routine writes, or gives to a var parameter, is a place's copy
  or the value made for the call itself, written where it is and released when the statement ends (TO-DO-PAS "Native
  Pascal: An Inline Routine's Written Parameter and a Unit's Inline Routines Counted as dcc64's Expansion"). Routines of
  the program and of another unit, a class's and a generic class's
  methods; under $INLINE AUTO a small routine not declared inline is still called where it has an interface value
  parameter, under $INLINE OFF at the call an inline routine is still expanded, one declared under $INLINE OFF is
  called. Each _AddRef and _Release of the objects is written, each Initialize, Assign and Finalize of a managed record,
  and a string parameter's count, as a variable's, a call's result's and a constant's (StringRefCount; TO-DO-PAS "Native
  Pascal: System's StringRefCount").
  A routine whose address is taken, one called before its body, a method that implements an interface's, and a property's
  reader and writer: dcc64 calls a copy of the routine there and expands its other calls, a property's uses after the
  reader's or writer's body among them, which count as above (TO-DO-PAS "Native Pascal: A Called Copy Beside an Inline
  Routine's Expansions, as dcc64"). The program is also built against its unit's .nlib, whose view records its inline
  routines (TO-DO-PAS "Native Pascal: A Unit's Inline Routines Counted as dcc64's Expansion From Its .nlib").
  The output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  SysUtils, Variants, InlineValueParameterCountsA;

type
  TObj = class
    procedure M(I: IInterface); inline;
    class procedure CM(V: Variant); inline;
  end;

  TGen<T> = class
    class procedure G(I: IInterface; X: T); inline;
  end;

  TProcI = procedure(I: IInterface);
  TProcS = procedure(S: string);
  TProcM = procedure(M: TM);
  TProcV = procedure(V: Variant);
  TProcR = procedure(R: TRec);

  IShow = interface
    ['{6A1B2C3D-4E5F-4071-8293-A4B5C6D7E8F9}']
    procedure Show(I: IInterface);
  end;

  TShower = class(TInterfacedObject, IShow)
    procedure Show(I: IInterface); inline;
  end;

  TProps = class
    procedure Early(const I: IInterface);
    procedure SetI(I: IInterface); inline;
    function GetB(I: IInterface): Boolean; inline;
    procedure SetW(I: IInterface); inline;
    procedure M(I: IInterface); inline;
    property PI: IInterface write SetI;
    property PB[I: IInterface]: Boolean read GetB;
    property PW: IInterface write SetW;
  end;

  TSubProps = class(TProps)
    procedure N(I: IInterface);
  end;

procedure IV(I: IInterface); inline;
begin
  Writeln('  in IV ', I <> nil);
end;

procedure IVU(I: IInterface); inline;
begin
  Writeln('  in IVU');
end;

procedure IVM(I: IInterface); inline;
begin
  I := nil;
  Writeln('  in IVM');
end;

procedure ICU(const I: IInterface); inline;
begin
  Writeln('  in ICU');
end;

function IF1(I: IInterface): Boolean; inline;
begin
  Result := I <> nil;
end;

procedure VV(V: Variant); inline;
begin
  Writeln('  in VV ', TVarData(V).VType);
end;

procedure VVU(V: Variant); inline;
begin
  Writeln('  in VVU');
end;

procedure VCU(const V: Variant); inline;
begin
  Writeln('  in VCU');
end;

procedure VVM(V: Variant); inline;
begin
  V := 1;
  Writeln('  in VVM');
end;

procedure RV(R: TRec); inline;
begin
  Writeln('  in RV ', R.N);
end;

procedure RVM(R: TRec); inline;
begin
  R.N := 5;
  Writeln('  in RVM ', R.N);
end;

procedure RVU(R: TRec); inline;
begin
  Writeln('  in RVU');
end;

procedure MV(M: TM); inline;
begin
  Writeln('  in MV ', M.N);
end;

procedure MVM(M: TM); inline;
begin
  M.N := 7;
  Writeln('  in MVM ', M.N);
end;

procedure TouchV(var V: Variant);
begin
end;

procedure TouchR(var R: TRec);
begin
end;

procedure VVL(V: Variant); inline;
begin
  Writeln('  in VVL ', TVarData(V).VType);
  V := 1;
  Writeln('  in VVL written');
end;

procedure VVP(V: Variant); inline;
begin
  TouchV(V);
  Writeln('  in VVP ', TVarData(V).VType);
end;

function VF(V: Variant): Integer; inline;
begin
  V := 2;
  Result := V;
end;

procedure RVI(R: TRec); inline;
begin
  R.I := nil;
  Writeln('  in RVI ', R.N);
end;

procedure RVP(R: TRec); inline;
begin
  TouchR(R);
  Writeln('  in RVP ', R.N);
end;

function RF(R: TRec): Integer; inline;
begin
  R.N := 9;
  Result := R.N;
end;

procedure IVL(I: IInterface); inline;
begin
  Writeln('  in IVL ', I <> nil);
  I := nil;
  Writeln('  in IVL written');
end;

function IF2(I: IInterface): Boolean; inline;
begin
  Result := I <> nil;
  I := nil;
end;

function MakeS(const T: string): string;
begin
  Result := T + '!';
end;

function MakeA(const T: AnsiString): AnsiString;
begin
  Result := T + '!';
end;

procedure SV(S: string); inline;
begin
  Writeln('  in SV ', StringRefCount(S));
end;

procedure SVU(S: string); inline;
begin
  Writeln('  in SVU');
end;

procedure SVM(S: string); inline;
begin
  Writeln('  in SVM ', StringRefCount(S));
  S := S + 'x';
  Writeln('  in SVM written ', StringRefCount(S));
end;

procedure SCV(const S: string); inline;
begin
  Writeln('  in SCV ', StringRefCount(S));
end;

function SF(S: string): Integer; inline;
begin
  Result := StringRefCount(S);
end;

procedure AV(S: AnsiString); inline;
begin
  Writeln('  in AV ', StringRefCount(S));
end;

procedure AVM(S: AnsiString); inline;
begin
  S := S + 'y';
  Writeln('  in AVM ', StringRefCount(S));
end;

procedure TObj.M(I: IInterface);
begin
  Writeln('  in M ', I <> nil);
end;

class procedure TObj.CM(V: Variant);
begin
  Writeln('  in CM ', TVarData(V).VType);
end;

class procedure TGen<T>.G(I: IInterface; X: T);
begin
  Writeln('  in G ', I <> nil);
end;

procedure CIV(I: IInterface);
begin
  Writeln('  in CIV ', I <> nil);
end;

procedure CVV(V: Variant);
begin
  Writeln('  in CVV ', TVarData(V).VType);
end;

procedure CMV(M: TM);
begin
  Writeln('  in CMV ', M.N);
end;

{$INLINE AUTO}
function AF(I: IInterface): Boolean;
begin
  Result := I <> nil;
end;

function AFI(I: IInterface): Boolean; inline;
begin
  Result := I <> nil;
end;
{$INLINE ON}

function NF(I: IInterface): Boolean;
begin
  Result := I <> nil;
end;

{$INLINE OFF}
function OFI(I: IInterface): Boolean; inline;
begin
  Result := I <> nil;
end;
{$INLINE ON}

procedure PEarly(I: IInterface); inline; forward;

procedure CallEarly(const A: IInterface);
begin
  Writeln(' PEarly(A) before its body'); PEarly(A); Writeln(' after');
end;

procedure PEarly(I: IInterface);
begin
  Writeln('  in PEarly ', I <> nil);
end;

procedure PAddr(I: IInterface); inline;
begin
  Writeln('  in PAddr ', I <> nil);
end;

procedure PIW(I: IInterface); inline;
begin
  Writeln('  in PIW ', I <> nil);
  I := nil;
  Writeln('  in PIW written');
end;

procedure PStr(S: string); inline;
begin
  Writeln('  in PStr ', StringRefCount(S));
end;

procedure PStrW(S: string); inline;
begin
  Writeln('  in PStrW ', StringRefCount(S));
  S := S + 'x';
  Writeln('  in PStrW written ', StringRefCount(S));
end;

procedure PMan(M: TM); inline;
begin
  Writeln('  in PMan ', M.N);
end;

procedure PVar(V: Variant); inline;
begin
  Writeln('  in PVar ', TVarData(V).VType);
end;

procedure PRec(R: TRec); inline;
begin
  Writeln('  in PRec ', R.N);
end;

procedure TShower.Show(I: IInterface);
begin
  Writeln('  in Show ', I <> nil);
end;

procedure TProps.Early(const I: IInterface);
begin
  Writeln(' PI := I before SetI''s body'); PI := I; Writeln(' after');
end;

procedure TProps.SetI(I: IInterface);
begin
  Writeln('  in SetI ', I <> nil);
end;

function TProps.GetB(I: IInterface): Boolean;
begin
  Result := I <> nil;
end;

procedure TProps.SetW(I: IInterface);
begin
  Writeln('  in SetW ', I <> nil);
  I := nil;
  Writeln('  in SetW written');
end;

procedure TProps.M(I: IInterface);
begin
  Writeln('  in M ', I <> nil);
end;

procedure TSubProps.N(I: IInterface);
begin
  Writeln(' inherited M(I)'); inherited M(I); Writeln(' after');
end;

procedure Interfaces;
var
  A: IInterface;
  O: TObj;
begin
  Writeln('Interfaces');
  A := NewI('A');
  O := TObj.Create;
  Writeln(' IV(A)'); IV(A); Writeln(' after');
  Writeln(' IVU(A)'); IVU(A); Writeln(' after');
  Writeln(' IVM(A)'); IVM(A); Writeln(' after');
  Writeln(' IV(NewI(B))'); IV(NewI('B')); Writeln(' after');
  Writeln(' IVU(NewI(C))'); IVU(NewI('C')); Writeln(' after');
  Writeln(' ICU(NewI(D))'); ICU(NewI('D')); Writeln(' after');
  Writeln(' IF1(A)'); Writeln(IF1(A)); Writeln(' after');
  Writeln(' if IF1(A)'); if IF1(A) then Writeln('  then'); Writeln(' after');
  Writeln(' O.M(A)'); O.M(A); Writeln(' after');
  Writeln(' TGen<Integer>.G(A, 1)'); TGen<Integer>.G(A, 1); Writeln(' after');
  Writeln(' CIV(A)'); CIV(A); Writeln(' after');
  Writeln(' UIV(A)'); UIV(A); Writeln(' after');
  Writeln(' UIVU(A)'); UIVU(A); Writeln(' after');
  Writeln(' UIVM(A)'); UIVM(A); Writeln(' after');
  Writeln(' UIV(NewI(E))'); UIV(NewI('E')); Writeln(' after');
  O.Free;
  Writeln(' A := nil'); A := nil;
  Writeln(' end');
end;

procedure Variants_;
var
  A: IInterface;
  V: Variant;
  VS: array[0..1] of Variant;
begin
  Writeln('Variants');
  A := NewI('F');
  V := A;
  VS[1] := A;
  Writeln(' VV(V)'); VV(V); Writeln(' after');
  Writeln(' VV(VS[1])'); VV(VS[1]); Writeln(' after');
  Writeln(' VVU(V)'); VVU(V); Writeln(' after');
  Writeln(' VVM(V)'); VVM(V); Writeln(' after');
  Writeln(' VV(A)'); VV(A); Writeln(' after');
  Writeln(' VV(MakeV(A))'); VV(MakeV(A)); Writeln(' after');
  Writeln(' VVU(MakeV(A))'); VVU(MakeV(A)); Writeln(' after');
  Writeln(' VCU(MakeV(A))'); VCU(MakeV(A)); Writeln(' after');
  Writeln(' TObj.CM(V)'); TObj.CM(V); Writeln(' after');
  Writeln(' CVV(V)'); CVV(V); Writeln(' after');
  Writeln(' UVV(V)'); UVV(V); Writeln(' after');
  Writeln(' UVV(A)'); UVV(A); Writeln(' after');
  Writeln(' V, VS[1], A := nil'); V := Null; VS[1] := Null; A := nil;
  Writeln(' end');
end;

procedure Records;
var
  R: TRec;
  M: TM;
  A: IInterface;
begin
  Writeln('Records');
  R.N := 3;
  R.I := NewI('G');
  A := NewI('H');
  M.N := 4;
  Writeln(' RV(R)'); RV(R); Writeln(' after');
  Writeln(' RVM(R)'); RVM(R); Writeln(' after ', R.N);
  Writeln(' RVU(MakeR(A))'); RVU(MakeR(A)); Writeln(' after');
  Writeln(' RV(MakeR(A))'); RV(MakeR(A)); Writeln(' after');
  Writeln(' URV(R)'); URV(R); Writeln(' after');
  Writeln(' MV(M)'); MV(M); Writeln(' after');
  Writeln(' MVM(M)'); MVM(M); Writeln(' after ', M.N);
  Writeln(' CMV(M)'); CMV(M); Writeln(' after');
  Writeln(' UMV(M)'); UMV(M); Writeln(' after');
  Writeln(' R.I, A := nil'); R.I := nil; A := nil;
  Writeln(' end');
end;

procedure Written;
var
  A: IInterface;
  V: Variant;
  R: TRec;
begin
  Writeln('Written');
  A := NewI('K');
  V := A;
  R.N := 3;
  R.I := NewI('L');
  Writeln(' VVM(MakeV(A))'); VVM(MakeV(A)); Writeln(' after');
  Writeln(' VVM(A)'); VVM(A); Writeln(' after');
  Writeln(' VVL(MakeV(A))'); VVL(MakeV(A)); Writeln(' after');
  Writeln(' VVL(V)'); VVL(V); Writeln(' after');
  Writeln(' VVP(MakeV(A))'); VVP(MakeV(A)); Writeln(' after');
  Writeln(' VVP(V)'); VVP(V); Writeln(' after');
  Writeln(' VF(MakeV(A))'); Writeln(VF(MakeV(A))); Writeln(' after');
  Writeln(' VF(V)'); Writeln(VF(V)); Writeln(' after');
  Writeln(' if VF(MakeV(A))'); if VF(MakeV(A)) = 2 then Writeln('  then'); Writeln(' after');
  Writeln(' RVM(MakeR(A))'); RVM(MakeR(A)); Writeln(' after');
  Writeln(' RVI(MakeR(A))'); RVI(MakeR(A)); Writeln(' after');
  Writeln(' RVI(R)'); RVI(R); Writeln(' after ', R.I <> nil);
  Writeln(' RVP(MakeR(A))'); RVP(MakeR(A)); Writeln(' after');
  Writeln(' RVP(R)'); RVP(R); Writeln(' after');
  Writeln(' RF(MakeR(A))'); Writeln(RF(MakeR(A))); Writeln(' after');
  Writeln(' IVM(NewI(M))'); IVM(NewI('M')); Writeln(' after');
  Writeln(' IVL(NewI(N))'); IVL(NewI('N')); Writeln(' after');
  Writeln(' IVL(A)'); IVL(A); Writeln(' after');
  Writeln(' IF2(NewI(O))'); Writeln(IF2(NewI('O'))); Writeln(' after');
  Writeln(' IF2(A)'); Writeln(IF2(A)); Writeln(' after');
  Writeln(' V, R.I, A := nil'); V := Null; R.I := nil; A := nil;
  Writeln(' end');
end;

procedure Strings;
var
  S: string;
  A: AnsiString;
begin
  Writeln('Strings');
  S := MakeS('s');
  A := MakeA('a');
  Writeln(' SV(S)'); SV(S); Writeln(' after ', StringRefCount(S));
  Writeln(' SV(MakeS)'); SV(MakeS('m')); Writeln(' after');
  Writeln(' SV(constant)'); SV('constant'); Writeln(' after');
  Writeln(' SV(S + S)'); SV(S + S); Writeln(' after');
  Writeln(' SVU(S)'); SVU(S); Writeln(' after ', StringRefCount(S));
  Writeln(' SVM(S)'); SVM(S); Writeln(' after ', StringRefCount(S), ' ', S);
  Writeln(' SVM(MakeS)'); SVM(MakeS('n')); Writeln(' after');
  Writeln(' SCV(S)'); SCV(S); Writeln(' after');
  Writeln(' SCV(MakeS)'); SCV(MakeS('c')); Writeln(' after');
  Writeln(' SF(S)'); Writeln(SF(S)); Writeln(' after');
  Writeln(' SF(MakeS)'); Writeln(SF(MakeS('f'))); Writeln(' after');
  Writeln(' AV(A)'); AV(A); Writeln(' after ', StringRefCount(A));
  Writeln(' AV(MakeA)'); AV(MakeA('b')); Writeln(' after');
  Writeln(' AV(AnsiString(S))'); AV(AnsiString(S)); Writeln(' after');
  Writeln(' AVM(A)'); AVM(A); Writeln(' after ', StringRefCount(A), ' ', A);
  Writeln(' AVM(MakeA)'); AVM(MakeA('d')); Writeln(' after');
  Writeln(' end');
end;

procedure Switches;
var
  A: IInterface;
begin
  Writeln('Switches');
  A := NewI('J');
  Writeln(' AF(A)'); Writeln(AF(A)); Writeln(' after');
  Writeln(' AFI(A)'); Writeln(AFI(A)); Writeln(' after');
  Writeln(' NF(A)'); Writeln(NF(A)); Writeln(' after');
  Writeln(' OFI(A)'); Writeln(OFI(A)); Writeln(' after');
  {$INLINE OFF}
  Writeln(' IV(A) off'); IV(A); Writeln(' after');
  {$INLINE AUTO}
  Writeln(' IV(A) auto'); IV(A); Writeln(' after');
  Writeln(' NF(A) auto'); Writeln(NF(A)); Writeln(' after');
  {$INLINE ON}
  Writeln(' A := nil'); A := nil;
  Writeln(' end');
end;

procedure Copies;
var
  A: IInterface;
  FI: TProcI;
  O: TShower;
  S: IShow;
begin
  Writeln('Copies');
  A := NewI('P');
  FI := PAddr;
  Writeln(' PAddr(A)'); PAddr(A); Writeln(' after');
  Writeln(' FI(A)'); FI(A); Writeln(' after');
  Writeln(' PAddr(NewI(Q))'); PAddr(NewI('Q')); Writeln(' after');
  Writeln(' FI(NewI(R))'); FI(NewI('R')); Writeln(' after');
  CallEarly(A);
  Writeln(' PEarly(A)'); PEarly(A); Writeln(' after');
  FI := PIW;
  Writeln(' PIW(A)'); PIW(A); Writeln(' after');
  Writeln(' FI(A) of PIW'); FI(A); Writeln(' after');
  Writeln(' PIW(NewI(S))'); PIW(NewI('S')); Writeln(' after');
  O := TShower.Create;
  S := O;
  Writeln(' O.Show(A)'); O.Show(A); Writeln(' after');
  Writeln(' S.Show(A)'); S.Show(A); Writeln(' after');
  S := nil;
  FI := UAddr;
  Writeln(' UAddr(A)'); UAddr(A); Writeln(' after');
  Writeln(' FI(A) of UAddr'); FI(A); Writeln(' after');
  FI := UIVM;
  Writeln(' UIVM(A)'); UIVM(A); Writeln(' after');
  Writeln(' FI(A) of UIVM'); FI(A); Writeln(' after');
  UEarlyCaller(A);
  ULate(A);
  Writeln(' UEarly(A)'); UEarly(A); Writeln(' after');
  Writeln(' A := nil'); A := nil;
  Writeln(' end');
end;

procedure CopiedValues;
var
  S: string;
  M: TM;
  R: TRec;
  V: Variant;
  A: IInterface;
  FS: TProcS;
  FM: TProcM;
  FV: TProcV;
  FR: TProcR;
begin
  Writeln('Copied values');
  S := MakeS('t');
  FS := PStr;
  Writeln(' PStr(S)'); PStr(S); Writeln(' after ', StringRefCount(S));
  Writeln(' FS(S)'); FS(S); Writeln(' after ', StringRefCount(S));
  Writeln(' PStr(MakeS)'); PStr(MakeS('u')); Writeln(' after');
  FS := PStrW;
  Writeln(' PStrW(S)'); PStrW(S); Writeln(' after ', StringRefCount(S), ' ', S);
  Writeln(' FS(S) of PStrW'); FS(S); Writeln(' after ', StringRefCount(S), ' ', S);
  M.N := 6;
  FM := PMan;
  Writeln(' PMan(M)'); PMan(M); Writeln(' after');
  Writeln(' FM(M)'); FM(M); Writeln(' after');
  FM := UMV;
  Writeln(' FM(M) of UMV'); FM(M); Writeln(' after');
  A := NewI('T');
  R.N := 3;
  R.I := A;
  V := A;
  FV := PVar;
  Writeln(' PVar(V)'); PVar(V); Writeln(' after');
  Writeln(' FV(V)'); FV(V); Writeln(' after');
  FV := UVV;
  Writeln(' UVV(V)'); UVV(V); Writeln(' after');
  Writeln(' FV(V) of UVV'); FV(V); Writeln(' after');
  FR := PRec;
  Writeln(' PRec(R)'); PRec(R); Writeln(' after');
  Writeln(' FR(R)'); FR(R); Writeln(' after');
  FR := URV;
  Writeln(' URV(R)'); URV(R); Writeln(' after');
  Writeln(' FR(R) of URV'); FR(R); Writeln(' after');
  Writeln(' V, R.I, A := nil'); V := Null; R.I := nil; A := nil;
  Writeln(' end');
end;

procedure Properties;
var
  A: IInterface;
  Q: TProps;
  T: TSubProps;
begin
  Writeln('Properties');
  A := NewI('U');
  Q := TProps.Create;
  Q.Early(A);
  Writeln(' Q.SetI(A)'); Q.SetI(A); Writeln(' after');
  Writeln(' Q.PI := A'); Q.PI := A; Writeln(' after');
  Writeln(' Q.PI := NewI(V)'); Q.PI := NewI('V'); Writeln(' after');
  Writeln(' Q.GetB(A)'); Writeln(Q.GetB(A)); Writeln(' after');
  Writeln(' Q.PB[A]'); Writeln(Q.PB[A]); Writeln(' after');
  Writeln(' Q.PB[NewI(W)]'); Writeln(Q.PB[NewI('W')]); Writeln(' after');
  Writeln(' Q.PW := A'); Q.PW := A; Writeln(' after');
  Writeln(' Q.PW := NewI(X)'); Q.PW := NewI('X'); Writeln(' after');
  Q.Free;
  T := TSubProps.Create;
  Writeln(' T.M(A)'); T.M(A); Writeln(' after');
  T.N(A);
  T.Free;
  Writeln(' A := nil'); A := nil;
  Writeln(' end');
end;

begin
  Interfaces;
  Variants_;
  Records;
  Written;
  Strings;
  Switches;
  Copies;
  CopiedValues;
  Properties;
  Writeln('end');
end.

(* Libraries: InlineValueParameterCountsA *)
(* Output:
Interfaces
    addref A 1
 IV(A)
  in IV TRUE
 after
 IVU(A)
  in IVU
 after
 IVM(A)
    addref A 2
    release A 1
  in IVM
 after
 IV(NewI(B))
    addref B 1
  in IV TRUE
    release B 0
    B freed
 after
 IVU(NewI(C))
    addref C 1
  in IVU
 after
 ICU(NewI(D))
    addref D 1
  in ICU
 after
 IF1(A)
TRUE
 after
 if IF1(A)
  then
 after
 O.M(A)
  in M TRUE
 after
 TGen<Integer>.G(A, 1)
  in G TRUE
 after
 CIV(A)
    addref A 2
  in CIV TRUE
    release A 1
 after
 UIV(A)
  in UIV TRUE
 after
 UIVU(A)
  in UIVU
 after
 UIVM(A)
    addref A 2
    release A 1
  in UIVM
 after
 UIV(NewI(E))
    addref E 1
  in UIV TRUE
    release E 0
    E freed
 after
 A := nil
    release A 0
    A freed
 end
    release D 0
    D freed
    release C 0
    C freed
Variants
    addref F 1
    addref F 2
    addref F 3
 VV(V)
    addref F 4
  in VV 13
    release F 3
 after
 VV(VS[1])
    addref F 4
  in VV 13
    release F 3
 after
 VVU(V)
  in VVU
 after
 VVM(V)
    addref F 4
    release F 3
  in VVM
 after
 VV(A)
    addref F 4
  in VV 13
    release F 3
 after
 VV(MakeV(A))
    addref F 4
  in VV 13
    release F 3
 after
 VVU(MakeV(A))
    addref F 4
  in VVU
 after
 VCU(MakeV(A))
    addref F 5
  in VCU
 after
 TObj.CM(V)
    addref F 6
  in CM 13
    release F 5
 after
 CVV(V)
    addref F 6
  in CVV 13
    release F 5
 after
 UVV(V)
    addref F 6
  in UVV 13
    release F 5
 after
 UVV(A)
    addref F 6
  in UVV 13
    release F 5
 after
 V, VS[1], A := nil
    release F 4
    release F 3
    release F 2
 end
    release F 1
    release F 0
    F freed
    init
Records
    addref G 1
    addref G 2
    addref H 1
 RV(R)
    addref G 3
  in RV 3
    release G 2
 after
 RVM(R)
    addref G 3
  in RVM 5
    release G 2
 after 3
 RVU(MakeR(A))
    addref H 2
  in RVU
 after
 RV(MakeR(A))
    addref H 3
  in RV 1
    release H 2
 after
 URV(R)
    addref G 3
  in URV 3
    release G 2
 after
 MV(M)
    init
    assign 4
  in MV 4
    final 4
 after
 MVM(M)
    init
    assign 4
  in MVM 7
    final 7
 after 4
 CMV(M)
    init
    assign 4
  in CMV 4
    final 4
 after
 UMV(M)
    init
    assign 4
  in UMV 4
    final 4
 after
 R.I, A := nil
    release G 1
    release H 1
 end
    final 4
    release H 0
    H freed
    release G 0
    G freed
Written
    addref K 1
    addref K 2
    addref L 1
    addref L 2
 VVM(MakeV(A))
    addref K 3
    release K 2
  in VVM
 after
 VVM(A)
    addref K 3
    release K 2
  in VVM
 after
 VVL(MakeV(A))
    addref K 3
  in VVL 13
    release K 2
  in VVL written
 after
 VVL(V)
    addref K 3
  in VVL 13
    release K 2
  in VVL written
 after
 VVP(MakeV(A))
    addref K 3
  in VVP 13
    release K 2
 after
 VVP(V)
    addref K 3
  in VVP 13
    release K 2
 after
 VF(MakeV(A))
    addref K 3
    release K 2
2
 after
 VF(V)
    addref K 3
    release K 2
2
 after
 if VF(MakeV(A))
    addref K 3
    release K 2
  then
 after
 RVM(MakeR(A))
    addref K 3
  in RVM 5
    release K 2
 after
 RVI(MakeR(A))
    addref K 3
    release K 2
  in RVI 1
 after
 RVI(R)
    addref L 3
    release L 2
  in RVI 3
 after TRUE
 RVP(MakeR(A))
    addref K 3
  in RVP 1
    release K 2
 after
 RVP(R)
    addref L 3
  in RVP 3
    release L 2
 after
 RF(MakeR(A))
    addref K 3
9
    release K 2
 after
 IVM(NewI(M))
    addref M 1
    release M 0
    M freed
  in IVM
 after
 IVL(NewI(N))
    addref N 1
  in IVL TRUE
    release N 0
    N freed
  in IVL written
 after
 IVL(A)
    addref K 3
  in IVL TRUE
    release K 2
  in IVL written
 after
 IF2(NewI(O))
    addref O 1
    release O 0
    O freed
TRUE
 after
 IF2(A)
    addref K 3
    release K 2
TRUE
 after
 V, R.I, A := nil
    release K 1
    release L 1
    release K 0
    K freed
 end
    release L 0
    L freed
Strings
 SV(S)
  in SV 1
 after 1
 SV(MakeS)
  in SV 1
 after
 SV(constant)
  in SV -1
 after
 SV(S + S)
  in SV 1
 after
 SVU(S)
  in SVU
 after 1
 SVM(S)
  in SVM 2
  in SVM written 1
 after 1 s!
 SVM(MakeS)
  in SVM 1
  in SVM written 1
 after
 SCV(S)
  in SCV 1
 after
 SCV(MakeS)
  in SCV 1
 after
 SF(S)
1
 after
 SF(MakeS)
1
 after
 AV(A)
  in AV 1
 after 1
 AV(MakeA)
  in AV 1
 after
 AV(AnsiString(S))
  in AV 1
 after
 AVM(A)
  in AVM 1
 after 1 a!
 AVM(MakeA)
  in AVM 1
 after
 end
Switches
    addref J 1
 AF(A)
    addref J 2
    release J 1
TRUE
 after
 AFI(A)
TRUE
 after
 NF(A)
    addref J 2
    release J 1
TRUE
 after
 OFI(A)
    addref J 2
    release J 1
TRUE
 after
 IV(A) off
  in IV TRUE
 after
 IV(A) auto
  in IV TRUE
 after
 NF(A) auto
    addref J 2
    release J 1
TRUE
 after
 A := nil
    release J 0
    J freed
 end
Copies
    addref P 1
 PAddr(A)
  in PAddr TRUE
 after
 FI(A)
    addref P 2
  in PAddr TRUE
    release P 1
 after
 PAddr(NewI(Q))
    addref Q 1
  in PAddr TRUE
    release Q 0
    Q freed
 after
 FI(NewI(R))
    addref R 1
    addref R 2
  in PAddr TRUE
    release R 1
 after
 PEarly(A) before its body
    addref P 2
  in PEarly TRUE
    release P 1
 after
 PEarly(A)
  in PEarly TRUE
 after
 PIW(A)
    addref P 2
  in PIW TRUE
    release P 1
  in PIW written
 after
 FI(A) of PIW
    addref P 2
  in PIW TRUE
    release P 1
  in PIW written
 after
 PIW(NewI(S))
    addref S 1
  in PIW TRUE
    release S 0
    S freed
  in PIW written
 after
 O.Show(A)
  in Show TRUE
 after
 S.Show(A)
    addref P 2
  in Show TRUE
    release P 1
 after
 UAddr(A)
  in UAddr TRUE
 after
 FI(A) of UAddr
    addref P 2
  in UAddr TRUE
    release P 1
 after
 UIVM(A)
    addref P 2
    release P 1
  in UIVM
 after
 FI(A) of UIVM
    addref P 2
    release P 1
  in UIVM
 after
 UEarly(I) before its body
    addref P 2
  in UEarly TRUE
    release P 1
 after
 UEarly(I) after its body
  in UEarly TRUE
 after
 UEarly(A)
  in UEarly TRUE
 after
 A := nil
    release P 0
    P freed
 end
    release R 0
    R freed
    init
Copied values
 PStr(S)
  in PStr 1
 after 1
 FS(S)
  in PStr 2
 after 1
 PStr(MakeS)
  in PStr 1
 after
 PStrW(S)
  in PStrW 2
  in PStrW written 1
 after 1 t!
 FS(S) of PStrW
  in PStrW 2
  in PStrW written 1
 after 1 t!
 PMan(M)
    init
    assign 6
  in PMan 6
    final 6
 after
 FM(M)
    init
    assign 6
  in PMan 6
    final 6
 after
 FM(M) of UMV
    init
    assign 6
  in UMV 6
    final 6
 after
    addref T 1
    addref T 2
    addref T 3
 PVar(V)
    addref T 4
  in PVar 13
    release T 3
 after
 FV(V)
    addref T 4
  in PVar 13
    release T 3
 after
 UVV(V)
    addref T 4
  in UVV 13
    release T 3
 after
 FV(V) of UVV
    addref T 4
  in UVV 13
    release T 3
 after
 PRec(R)
    addref T 4
  in PRec 3
    release T 3
 after
 FR(R)
    addref T 4
  in PRec 3
    release T 3
 after
 URV(R)
    addref T 4
  in URV 3
    release T 3
 after
 FR(R) of URV
    addref T 4
  in URV 3
    release T 3
 after
 V, R.I, A := nil
    release T 2
    release T 1
    release T 0
    T freed
 end
    final 6
Properties
    addref U 1
 PI := I before SetI's body
    addref U 2
  in SetI TRUE
    release U 1
 after
 Q.SetI(A)
  in SetI TRUE
 after
 Q.PI := A
  in SetI TRUE
 after
 Q.PI := NewI(V)
    addref V 1
  in SetI TRUE
    release V 0
    V freed
 after
 Q.GetB(A)
TRUE
 after
 Q.PB[A]
TRUE
 after
 Q.PB[NewI(W)]
    addref W 1
TRUE
    release W 0
    W freed
 after
 Q.PW := A
    addref U 2
  in SetW TRUE
    release U 1
  in SetW written
 after
 Q.PW := NewI(X)
    addref X 1
  in SetW TRUE
    release X 0
    X freed
  in SetW written
 after
 T.M(A)
  in M TRUE
 after
    addref U 2
 inherited M(I)
  in M TRUE
 after
    release U 1
 A := nil
    release U 0
    U freed
 end
end
*)
