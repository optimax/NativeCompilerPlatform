program InlineArgumentCounts;
{ An inline routine's arguments released where dcc64 37.0 releases them as it expands the routine, which npas did not
  until TO-DO-PAS "Native Pascal: An Inline Routine's Const Variant Argument Released After the Call": the variant made
  of an interface for a Variant parameter, and a call's variant or record result given to a parameter, released when the
  statement ends (an if, while or repeat statement's condition when it has been evaluated, before the branch or the
  body; a case or for statement when it ends), where a routine's call keeps them until the routine ends; a call's
  interface result given to a const parameter kept so too, as dcc64 keeps it. A method and a generic class's method
  declared inline, one with a try statement, an Exit, a nested routine or a local variable are expanded; a routine whose
  body comes after the call and a virtual method are not, and an argument a routine never names is not made into a
  variant at all. Each _AddRef and _Release of the objects is written. Written for these checks. }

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

  TObj = class
    procedure M(const V: Variant); inline;
    class procedure CM(const V: Variant); inline;
    procedure VM(const V: Variant); virtual;
  end;

  TGen<T> = class
    class procedure G(const V: Variant; X: T); inline;
  end;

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

function NewI(const Name: string): IInterface;
begin
  Result := TCounted.Create(Name);
end;

function MakeR(const I: IInterface): TRec;
begin
  Result.N := 1;
  Result.I := I;
end;

function MakeV(const I: IInterface): Variant;
begin
  Result := I;
end;

procedure Later(const V: Variant); inline; forward;

procedure InlCV(const V: Variant); inline;
begin
  Writeln('  in InlCV ', TVarData(V).VType);
end;

procedure InlCI(const I: IInterface); inline;
begin
  Writeln('  in InlCI ', I <> nil);
end;

procedure InlCS(const S: string); inline;
begin
  Writeln('  in InlCS ', S);
end;

procedure InlCR(const R: TRec); inline;
begin
  Writeln('  in InlCR ', R.N);
end;

function InlF(const V: Variant): Integer; inline;
begin
  Result := TVarData(V).VType;
end;

function Twice(const V: Variant): Integer; inline;
begin
  Result := InlF(V) * 2;
end;

procedure WithTry(const V: Variant); inline;
begin
  try
    Writeln('  in WithTry ', TVarData(V).VType);
  finally
    Writeln('  finally');
  end;
end;

procedure WithExit(const V: Variant); inline;
begin
  if TVarData(V).VType = 13 then
  begin
    Writeln('  exit');
    Exit;
  end;
  Writeln('  no exit');
end;

procedure WithNested(const V: Variant); inline;

  procedure Inner;
  begin
    Writeln('  in Inner');
  end;

begin
  Writeln('  in WithNested ', TVarData(V).VType);
end;

procedure WithLocal(const V: Variant); inline;
var
  S: string;
begin
  S := 'local';
  Writeln('  in WithLocal ', S);
end;

procedure TObj.M(const V: Variant);
begin
  Writeln('  in M ', TVarData(V).VType);
end;

class procedure TObj.CM(const V: Variant);
begin
  Writeln('  in CM ', TVarData(V).VType);
end;

procedure TObj.VM(const V: Variant);
begin
  Writeln('  in VM ', TVarData(V).VType);
end;

class procedure TGen<T>.G(const V: Variant; X: T);
begin
  Writeln('  in G ', TVarData(V).VType);
end;

procedure CV(const V: Variant);
begin
  Writeln('  in CV ', TVarData(V).VType);
end;

procedure CI(const I: IInterface);
begin
  Writeln('  in CI ', I <> nil);
end;

procedure CR(const R: TRec);
begin
  Writeln('  in CR ', R.N);
end;

procedure Show(N: Integer);
begin
  Writeln('  Show ', N);
end;

procedure Arguments;
var
  A, B: IInterface;
  K: Integer;
begin
  Writeln('Arguments');
  A := NewI('A');
  B := NewI('B');
  Writeln(' InlCV(A)');
  InlCV(A);
  Writeln(' after');
  Writeln(' InlCV(MakeV(B))');
  InlCV(MakeV(B));
  Writeln(' after');
  Writeln(' InlCI(NewI(C))');
  InlCI(NewI('C'));
  Writeln(' after');
  Writeln(' InlCR(MakeR(A))');
  InlCR(MakeR(A));
  Writeln(' after');
  Writeln(' InlCS');
  InlCS(IntToStr(5) + 'x');
  Writeln(' K := InlF(A)');
  K := InlF(A);
  Writeln(' after ', K);
  Writeln(' Writeln(InlF(B))');
  Writeln(InlF(B));
  Writeln(' loop InlCV(A)');
  for K := 1 to 2 do
    InlCV(A);
  Writeln(' CV(A)');
  CV(A);
  Writeln(' CI(NewI(E))');
  CI(NewI('E'));
  Writeln(' CR(MakeR(B))');
  CR(MakeR(B));
  Writeln(' A, B := nil');
  A := nil;
  B := nil;
  Writeln(' end');
end;

procedure Contexts;
var
  A: IInterface;
  K: Integer;
  O: TObj;
begin
  Writeln('Contexts');
  A := NewI('D');
  O := TObj.Create;
  Writeln(' if InlF(A) = 13');
  if InlF(A) = 13 then
    Writeln('  then');
  Writeln(' while');
  K := 0;
  while (K < 1) and (InlF(A) = 13) do
  begin
    Writeln('  body');
    Inc(K);
  end;
  Writeln(' two in one');
  Writeln(InlF(A), ' ', InlF(A));
  Writeln(' Show(InlF(A))');
  Show(InlF(A));
  Writeln(' case');
  case InlF(A) of
    13: Writeln('  thirteen');
  end;
  Writeln(' for');
  for K := InlF(A) to 13 do
    Writeln('  for body');
  Writeln(' repeat');
  repeat
    Writeln('  repeat body');
  until InlF(A) = 13;
  Writeln(' O.M(A)');
  O.M(A);
  Writeln(' TObj.CM(A)');
  TObj.CM(A);
  Writeln(' TGen<Integer>.G(A, 1)');
  TGen<Integer>.G(A, 1);
  Writeln(' Twice(A)');
  K := Twice(A);
  Writeln(' WithTry(A)');
  WithTry(A);
  Writeln(' WithExit(A)');
  WithExit(A);
  Writeln(' WithNested(A)');
  WithNested(A);
  Writeln(' WithLocal(A)');
  WithLocal(A);
  Writeln(' Later(A)');
  Later(A);
  Writeln(' O.VM(A)');
  O.VM(A);
  Writeln(' after');
  O.Free;
  A := nil;
  Writeln(' end');
end;

procedure Later(const V: Variant);
begin
  Writeln('  in Later ', TVarData(V).VType);
end;

procedure AfterBody;
var
  A: IInterface;
begin
  Writeln('AfterBody');
  A := NewI('F');
  Writeln(' Later(A)');
  Later(A);
  Writeln(' then');
  A := nil;
  Writeln(' end');
end;

begin
  Arguments;
  Contexts;
  AfterBody;
  Writeln('end');
end.

(* Output:
Arguments
    addref A 1
    addref B 1
 InlCV(A)
    addref A 2
  in InlCV 13
    release A 1
 after
 InlCV(MakeV(B))
    addref B 2
  in InlCV 13
    release B 1
 after
 InlCI(NewI(C))
    addref C 1
  in InlCI TRUE
 after
 InlCR(MakeR(A))
    addref A 2
  in InlCR 1
    release A 1
 after
 InlCS
  in InlCS 5x
 K := InlF(A)
    addref A 2
    release A 1
 after 13
 Writeln(InlF(B))
    addref B 2
13
    release B 1
 loop InlCV(A)
    addref A 2
  in InlCV 13
    release A 1
    addref A 2
  in InlCV 13
    release A 1
 CV(A)
    addref A 2
  in CV 13
 CI(NewI(E))
    addref E 1
  in CI TRUE
 CR(MakeR(B))
    addref B 2
  in CR 1
 A, B := nil
    release A 1
    release B 1
 end
    release B 0
    B freed
    release E 0
    E freed
    release A 0
    A freed
    release C 0
    C freed
Contexts
    addref D 1
 if InlF(A) = 13
    addref D 2
    release D 1
  then
 while
    addref D 2
    release D 1
  body
 two in one
    addref D 2
13     addref D 3
13
    release D 2
    release D 1
 Show(InlF(A))
    addref D 2
  Show 13
    release D 1
 case
    addref D 2
  thirteen
    release D 1
 for
    addref D 2
  for body
    release D 1
 repeat
  repeat body
    addref D 2
    release D 1
 O.M(A)
    addref D 2
  in M 13
    release D 1
 TObj.CM(A)
    addref D 2
  in CM 13
    release D 1
 TGen<Integer>.G(A, 1)
    addref D 2
  in G 13
    release D 1
 Twice(A)
    addref D 2
    release D 1
 WithTry(A)
    addref D 2
  in WithTry 13
  finally
    release D 1
 WithExit(A)
    addref D 2
  exit
    release D 1
 WithNested(A)
    addref D 2
  in WithNested 13
    release D 1
 WithLocal(A)
  in WithLocal local
 Later(A)
    addref D 2
  in Later 13
 O.VM(A)
    addref D 3
  in VM 13
 after
    release D 2
 end
    release D 1
    release D 0
    D freed
AfterBody
    addref F 1
 Later(A)
    addref F 2
  in Later 13
    release F 1
 then
    release F 0
    F freed
 end
end
*)
