program VariantToDispatch;
{ A Variant converted to an IDispatch as dcc64 37.0 converts it (TO-DO-PAS "Native Pascal: A Variant Given to an
  Interface Other Than IInterface, as dcc64"): a varDispatch gives back the IDispatch it holds without asking its object
  (no QueryInterface), one made of an interface descending from IDispatch too; Empty gives nil; a varUnknown (whatever
  its object implements), Null, an integer and a string raise EVariantTypeCastError naming Dispatch. An IDispatch
  assigned to a variant that holds an interface releases that one before it is counted. Assigned to a
  variable, a field, an element, a property, Result, given to a value and a const parameter, and cast (IDispatch(V),
  compared, given, tested), each _AddRef, _Release and QueryInterface of the objects written. The output is dcc64
  37.0's. }

{$APPTYPE CONSOLE}

uses
  SysUtils, Variants;

type
  IDual = interface(IDispatch)
    ['{5C3E7A21-3333-4C1D-9E2F-000000000001}']
    procedure Z; stdcall;
  end;

  TDisp = class(TObject, IInterface, IDispatch, IDual)
    FName: string;
    FCount: Integer;
    constructor Create(const AName: string);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function GetTypeInfoCount(out Count: Integer): HResult; stdcall;
    function GetTypeInfo(Index, LocaleID: Integer; out TypeInfo): HResult; stdcall;
    function GetIDsOfNames(const IID: TGUID; Names: Pointer; NameCount, LocaleID: Integer; DispIDs: Pointer): HResult; stdcall;
    function Invoke(DispID: Integer; const IID: TGUID; LocaleID: Integer; Flags: Word; var Params; VarResult, ExcepInfo,
      ArgErr: Pointer): HResult; stdcall;
    procedure Z; stdcall;
  end;

  TPlain = class(TObject, IInterface)
    FName: string;
    FCount: Integer;
    constructor Create(const AName: string);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;

  THolder = record
    D: IDispatch;
  end;

  TOwner = class
    FD: IDispatch;
    property D: IDispatch read FD write FD;
  end;

constructor TDisp.Create(const AName: string);
begin
  FName := AName;
end;

function TDisp.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
  Writeln('    query ', FName, ' ', Result = 0);
end;

function TDisp._AddRef: Integer;
begin
  Inc(FCount);
  Result := FCount;
  Writeln('    addref ', FName, ' ', FCount);
end;

function TDisp._Release: Integer;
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

function TDisp.GetTypeInfoCount(out Count: Integer): HResult;
begin
  Count := 0;
  Result := E_NOTIMPL;
end;

function TDisp.GetTypeInfo(Index, LocaleID: Integer; out TypeInfo): HResult;
begin
  Result := E_NOTIMPL;
end;

function TDisp.GetIDsOfNames(const IID: TGUID; Names: Pointer; NameCount, LocaleID: Integer; DispIDs: Pointer): HResult;
begin
  Result := E_NOTIMPL;
end;

function TDisp.Invoke(DispID: Integer; const IID: TGUID; LocaleID: Integer; Flags: Word; var Params; VarResult, ExcepInfo,
  ArgErr: Pointer): HResult;
begin
  Result := E_NOTIMPL;
end;

procedure TDisp.Z;
begin
  Writeln('  Z of ', FName);
end;

constructor TPlain.Create(const AName: string);
begin
  FName := AName;
end;

function TPlain.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then Result := 0 else Result := E_NOINTERFACE;
  Writeln('    query ', FName, ' ', Result = 0);
end;

function TPlain._AddRef: Integer;
begin
  Inc(FCount);
  Result := FCount;
  Writeln('    addref ', FName, ' ', FCount);
end;

function TPlain._Release: Integer;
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

procedure PD(D: IDispatch);
begin
  Writeln('  in PD ', D <> nil);
end;

procedure PCD(const D: IDispatch);
begin
  Writeln('  in PCD ', D <> nil);
end;

function RD(const V: Variant): IDispatch;
begin
  Result := V;
end;

procedure Try_(const What: string; const V: Variant);
var
  D: IDispatch;
begin
  Writeln(' ', What);
  try
    D := V;
    Writeln('  got ', D <> nil);
  except
    on E: Exception do Writeln('  ', E.ClassName, ': ', E.Message);
  end;
end;

procedure Kinds;
var
  V: Variant;
  D: IDispatch;
  I: IInterface;
  X: IDual;
begin
  Writeln('Kinds');
  D := TDisp.Create('A');
  V := D;
  Writeln(' VType ', TVarData(V).VType);
  Try_('dispatch', V);
  X := TDisp.Create('D');
  V := X;
  Writeln(' VType ', TVarData(V).VType);
  Try_('dispatch of a dual interface', V);
  X := nil;
  I := TDisp.Create('B');
  V := I;
  Writeln(' VType ', TVarData(V).VType);
  Try_('unknown of a dispatch', V);
  I := TPlain.Create('C');
  V := I;
  Try_('unknown of a plain', V);
  V := Null;
  Try_('null', V);
  V := Unassigned;
  Try_('unassigned', V);
  V := 5;
  Try_('integer', V);
  V := 'text';
  Try_('string', V);
  V := Unassigned;
  I := nil;
  D := nil;
  Writeln(' end');
end;

procedure Places;
var
  V: Variant;
  D: IDispatch;
  H: THolder;
  O: TOwner;
  A: array[0..1] of IDispatch;
begin
  Writeln('Places');
  D := TDisp.Create('E');
  V := D;
  D := nil;
  Writeln(' D := V'); D := V; Writeln(' after');
  Writeln(' PD(V)'); PD(V); Writeln(' after');
  Writeln(' PCD(V)'); PCD(V); Writeln(' after');
  Writeln(' RD(V)'); Writeln(RD(V) <> nil); Writeln(' after');
  Writeln(' H.D := V'); H.D := V; Writeln(' after');
  Writeln(' A[1] := V'); A[1] := V; Writeln(' after');
  O := TOwner.Create;
  Writeln(' O.D := V'); O.D := V; Writeln(' after');
  Writeln(' clear');
  O.Free;
  A[1] := nil;
  H.D := nil;
  D := nil;
  V := Unassigned;
  Writeln(' end');
end;

procedure Typecasts;
var
  V: Variant;
  D: IDispatch;
begin
  Writeln('Typecasts');
  D := TDisp.Create('F');
  V := D;
  Writeln(' D := IDispatch(V)'); D := IDispatch(V); Writeln(' after');
  Writeln(' PD(IDispatch(V))'); PD(IDispatch(V)); Writeln(' after');
  Writeln(' IDispatch(V) = nil'); Writeln(IDispatch(V) = nil); Writeln(' after');
  Writeln(' D = IDispatch(V)'); Writeln(D = IDispatch(V)); Writeln(' after');
  Writeln(' Assigned(IDispatch(V))'); Writeln(Assigned(IDispatch(V))); Writeln(' after');
  V := Unassigned;
  Writeln(' IDispatch(Unassigned) = nil'); Writeln(IDispatch(V) = nil);
  Writeln(' clear');
  D := nil;
  Writeln(' end');
end;

begin
  Kinds;
  Places;
  Typecasts;
  Writeln('end');
end.

(* Output:
Kinds
    addref A 1
    addref A 2
 VType 9
 dispatch
    addref A 3
  got TRUE
    release A 2
    addref D 1
    release A 1
    addref D 2
 VType 9
 dispatch of a dual interface
    addref D 3
  got TRUE
    release D 2
    release D 1
    addref B 1
    release D 0
    D freed
    addref B 2
 VType 13
 unknown of a dispatch
  EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Dispatch)
    addref C 1
    release B 1
    release B 0
    B freed
    addref C 2
 unknown of a plain
  EVariantTypeCastError: Could not convert variant of type (Unknown) into type (Dispatch)
    release C 1
 null
  EVariantTypeCastError: Could not convert variant of type (Null) into type (Dispatch)
 unassigned
  got FALSE
 integer
  EVariantTypeCastError: Could not convert variant of type (Byte) into type (Dispatch)
 string
  EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Dispatch)
    release C 0
    C freed
    release A 0
    A freed
 end
Places
    addref E 1
    addref E 2
    release E 1
 D := V
    addref E 2
 after
 PD(V)
    addref E 3
    addref E 4
  in PD TRUE
    release E 3
 after
 PCD(V)
    addref E 4
  in PCD TRUE
 after
 RD(V)
    addref E 5
TRUE
 after
 H.D := V
    addref E 6
 after
 A[1] := V
    addref E 7
 after
 O.D := V
    addref E 8
 after
 clear
    release E 7
    release E 6
    release E 5
    release E 4
    release E 3
 end
    release E 2
    release E 1
    release E 0
    E freed
Typecasts
    addref F 1
    addref F 2
 D := IDispatch(V)
    addref F 3
    release F 2
 after
 PD(IDispatch(V))
    addref F 3
    addref F 4
  in PD TRUE
    release F 3
 after
 IDispatch(V) = nil
    addref F 4
FALSE
 after
 D = IDispatch(V)
    addref F 5
TRUE
 after
 Assigned(IDispatch(V))
    addref F 6
TRUE
 after
    release F 5
 IDispatch(Unassigned) = nil
TRUE
 clear
    release F 4
 end
    release F 3
    release F 2
    release F 1
    release F 0
    F freed
end
*)
