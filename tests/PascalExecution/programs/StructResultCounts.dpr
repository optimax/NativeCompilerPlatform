program StructResultCounts;
{ A function's Variant result and its result of a record holding an interface counted as dcc64 37.0 counts them, which
  npas did not until TO-DO-PAS "Native Pascal: A Variant or Record Result Holding an Interface Written Into the Caller's
  Variable": counted by what Result is given alone, as dcc64's function writes the caller's variable itself, where npas
  counted the interface once more as the function returned, an _AddRef and a _Release. A fresh variable takes the result
  so; a field and a global take it through a hidden local the routine's end releases, as dcc64's; and so does a variable
  the call is given too (V := PassV(V), I := PassI(I), an interface's too), copied after the call, the old value
  released as a variant's copy releases it. Each _AddRef and _Release of the objects is written. Written for these
  checks. }

{$APPTYPE CONSOLE}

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

  THolder = class
    FV: Variant;
    FR: TRec;
    FI: IInterface;
  end;

var
  GV: Variant;
  GR: TRec;
  GI: IInterface;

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

function MakeV(const I: IInterface): Variant;
begin
  Writeln('  MakeV');
  Result := I;
end;

function MakeR(const I: IInterface): TRec;
begin
  Writeln('  MakeR');
  Result.N := 1;
  Result.I := I;
end;

function MakeI(const I: IInterface): IInterface;
begin
  Writeln('  MakeI');
  Result := I;
end;

function PassV(const V: Variant): Variant;
begin
  Writeln('  PassV');
  Result := V;
end;

function PassR(const R: TRec): TRec;
begin
  Writeln('  PassR');
  Result := R;
end;

function PassI(const I: IInterface): IInterface;
begin
  Writeln('  PassI');
  Result := I;
end;

function PassVV(V: Variant): Variant;
begin
  Writeln('  PassVV');
  Result := V;
end;

function NewI(const Name: string): IInterface;
begin
  Result := TCounted.Create(Name);
end;

procedure VariantResults;
var
  A, B: IInterface;
  V: Variant;
  H: THolder;
begin
  Writeln('VariantResults');
  A := NewI('A');
  B := NewI('B');
  H := THolder.Create;
  Writeln(' V := MakeV(A) fresh');
  V := MakeV(A);
  Writeln(' H.FV := MakeV(A)');
  H.FV := MakeV(A);
  Writeln(' H.FV := MakeV(B)');
  H.FV := MakeV(B);
  Writeln(' GV := MakeV(A)');
  GV := MakeV(A);
  Writeln(' GV := MakeV(B)');
  GV := MakeV(B);
  Writeln(' V := PassV(V)');
  V := PassV(V);
  Writeln(' H.FV := PassV(H.FV)');
  H.FV := PassV(H.FV);
  Writeln(' GV := PassV(GV)');
  GV := PassV(GV);
  Writeln(' MakeV(A) discarded');
  MakeV(A);
  Writeln(' clears');
  H.FV := Unassigned;
  GV := Unassigned;
  H.Free;
  A := nil;
  B := nil;
  Writeln(' end');
end;

procedure ValueParameter;
var
  B: IInterface;
  V: Variant;
begin
  Writeln('ValueParameter');
  B := NewI('G');
  V := B;
  Writeln(' V := PassVV(V)');
  V := PassVV(V);
  B := nil;
  Writeln(' end');
end;

procedure RecordResults;
var
  A, B: IInterface;
  R: TRec;
  H: THolder;
begin
  Writeln('RecordResults');
  A := NewI('C');
  B := NewI('D');
  H := THolder.Create;
  Writeln(' R := MakeR(A) fresh');
  R := MakeR(A);
  Writeln(' R := MakeR(B) over A');
  R := MakeR(B);
  Writeln(' H.FR := MakeR(A)');
  H.FR := MakeR(A);
  Writeln(' H.FR := MakeR(B)');
  H.FR := MakeR(B);
  Writeln(' GR := MakeR(A)');
  GR := MakeR(A);
  Writeln(' GR := MakeR(B)');
  GR := MakeR(B);
  Writeln(' R := PassR(R)');
  R := PassR(R);
  Writeln(' GR := PassR(GR)');
  GR := PassR(GR);
  Writeln(' clears');
  H.FR.I := nil;
  GR.I := nil;
  H.Free;
  A := nil;
  B := nil;
  Writeln(' end');
end;

procedure InterfaceResults;
var
  A, B, I: IInterface;
  H: THolder;
begin
  Writeln('InterfaceResults');
  A := NewI('E');
  B := NewI('F');
  H := THolder.Create;
  Writeln(' I := MakeI(A) fresh');
  I := MakeI(A);
  Writeln(' I := MakeI(B) over A');
  I := MakeI(B);
  Writeln(' H.FI := MakeI(A)');
  H.FI := MakeI(A);
  Writeln(' H.FI := MakeI(B)');
  H.FI := MakeI(B);
  Writeln(' GI := MakeI(A)');
  GI := MakeI(A);
  Writeln(' GI := MakeI(B)');
  GI := MakeI(B);
  Writeln(' I := PassI(I)');
  I := PassI(I);
  Writeln(' clears');
  H.FI := nil;
  GI := nil;
  H.Free;
  A := nil;
  B := nil;
  Writeln(' end');
end;

function MakeS(const S: string): string;
begin
  Result := S + '!';
end;

function PassS(const S: string): string;
begin
  Result := S;
end;

procedure StringResults;
var
  S: string;
  H: THolder;
begin
  Writeln('StringResults');
  S := MakeS('a');
  S := MakeS(S);
  S := PassS(S);
  Writeln(' ', S);
  H := THolder.Create;
  H.FV := MakeS('b');
  H.FV := PassV(H.FV);
  Writeln(' ', H.FV);
  H.Free;
end;

begin
  VariantResults;
  ValueParameter;
  RecordResults;
  InterfaceResults;
  StringResults;
  Writeln('end');
end.

(* Output:
VariantResults
    addref A 1
    addref B 1
 V := MakeV(A) fresh
  MakeV
    addref A 2
 H.FV := MakeV(A)
  MakeV
    addref A 3
    addref A 4
 H.FV := MakeV(B)
  MakeV
    addref B 2
    release A 3
    addref B 3
 GV := MakeV(A)
  MakeV
    addref A 4
    addref A 5
 GV := MakeV(B)
  MakeV
    addref B 4
    release A 4
    addref B 5
 V := PassV(V)
  PassV
    addref A 5
    release A 4
    addref A 5
 H.FV := PassV(H.FV)
  PassV
    addref B 6
    release B 5
    addref B 6
 GV := PassV(GV)
  PassV
    addref B 7
    release B 6
    addref B 7
 MakeV(A) discarded
  MakeV
    addref A 6
 clears
    release B 6
    release B 5
    release A 5
    release B 4
 end
    release A 4
    release B 3
    release B 2
    release A 3
    release B 1
    release A 2
    release B 0
    B freed
    release A 1
    release A 0
    A freed
ValueParameter
    addref G 1
    addref G 2
 V := PassVV(V)
    addref G 3
  PassVV
    addref G 4
    release G 3
    release G 2
    addref G 3
    release G 2
 end
    release G 1
    release G 0
    G freed
RecordResults
    addref C 1
    addref D 1
 R := MakeR(A) fresh
  MakeR
    addref C 2
 R := MakeR(B) over A
  MakeR
    addref D 2
    release C 1
 H.FR := MakeR(A)
  MakeR
    addref C 2
    addref C 3
 H.FR := MakeR(B)
  MakeR
    addref D 3
    addref D 4
    release C 2
 GR := MakeR(A)
  MakeR
    addref C 3
    addref C 4
 GR := MakeR(B)
  MakeR
    addref D 5
    addref D 6
    release C 3
 R := PassR(R)
  PassR
    addref D 7
    addref D 8
    release D 7
 GR := PassR(GR)
  PassR
    addref D 8
    addref D 9
    release D 8
 clears
    release D 7
    release D 6
    release C 2
    release D 5
 end
    release D 4
    release D 3
    release D 2
    release C 1
    release D 1
    release C 0
    C freed
    release D 0
    D freed
InterfaceResults
    addref E 1
    addref F 1
 I := MakeI(A) fresh
  MakeI
    addref E 2
 I := MakeI(B) over A
  MakeI
    addref F 2
    release E 1
 H.FI := MakeI(A)
  MakeI
    addref E 2
    addref E 3
 H.FI := MakeI(B)
  MakeI
    addref F 3
    addref F 4
    release E 2
 GI := MakeI(A)
  MakeI
    addref E 3
    addref E 4
 GI := MakeI(B)
  MakeI
    addref F 5
    addref F 6
    release E 3
 I := PassI(I)
  PassI
    addref F 7
    addref F 8
    release F 7
 clears
    release F 6
    release F 5
    release E 2
    release F 4
 end
    release F 3
    release F 2
    release E 1
    release F 1
    release E 0
    E freed
    release F 0
    F freed
StringResults
 a!!
  PassV
 b!
end
*)
