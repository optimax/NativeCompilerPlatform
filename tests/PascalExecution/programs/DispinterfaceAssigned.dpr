program DispinterfaceAssigned;
{ A dispinterface assigned to IUnknown, IInterface and IDispatch and passed to their parameters, as dcc64 37.0 compiles
  it (TO-DO-PAS "Native Pascal: A Dispinterface Assigned to an IUnknown"): its reference is an IDispatch's, which the
  assignment counts as dcc64's does, nil too; a typecast of an IDispatch to it the same reference. }

{$APPTYPE CONSOLE}

type
  IThing = dispinterface
    ['{6B29FC40-CA47-1067-B31D-00DD010662DA}']
    function Value: Integer; dispid 1;
  end;

  TDispatched = class(TInterfacedObject, IDispatch)
  public
    function GetTypeInfoCount(out Count: Integer): HResult; stdcall;
    function GetTypeInfo(Index, LocaleID: Integer; out TypeInfo): HResult; stdcall;
    function GetIDsOfNames(const IID: TGUID; Names: Pointer; NameCount, LocaleID: Integer; DispIDs: Pointer): HResult;
      stdcall;
    function Invoke(DispID: Integer; const IID: TGUID; LocaleID: Integer; Flags: Word; var Params; VarResult, ExcepInfo,
      ArgErr: Pointer): HResult; stdcall;
    destructor Destroy; override;
  end;

  THolder = class
  public
    Thing: IThing;
    Unknown: IUnknown;
  end;

function TDispatched.GetTypeInfoCount(out Count: Integer): HResult;
begin
  Count := 0;
  Result := 0;
end;

function TDispatched.GetTypeInfo(Index, LocaleID: Integer; out TypeInfo): HResult;
begin
  Result := -1;
end;

function TDispatched.GetIDsOfNames(const IID: TGUID; Names: Pointer; NameCount, LocaleID: Integer; DispIDs: Pointer): HResult;
begin
  Result := -1;
end;

function TDispatched.Invoke(DispID: Integer; const IID: TGUID; LocaleID: Integer; Flags: Word; var Params; VarResult,
  ExcepInfo, ArgErr: Pointer): HResult;
begin
  Result := -1;
end;

destructor TDispatched.Destroy;
begin
  WriteLn('destroyed');
  inherited;
end;

var
  Obj: TDispatched;
  D: IDispatch;
  N, N2: IThing;
  U: IUnknown;
  I: IInterface;
  H: THolder;

procedure TakeUnknown(const X: IUnknown);
begin
  WriteLn('const IUnknown ', X = nil, ' count ', Obj.RefCount);
end;

procedure TakeDispatch(X: IDispatch);
begin
  WriteLn('IDispatch ', X = nil, ' count ', Obj.RefCount);
end;

begin
  U := N;
  I := N;
  D := N;
  WriteLn('nil: ', U = nil, ' ', I = nil, ' ', D = nil);
  Obj := TDispatched.Create;
  D := Obj;
  WriteLn('count ', Obj.RefCount);
  N := IThing(D);
  WriteLn('count after N := IThing(D) ', Obj.RefCount);
  U := N;
  WriteLn('count after U := N ', Obj.RefCount);
  I := N;
  WriteLn('count after I := N ', Obj.RefCount);
  H := THolder.Create;
  H.Thing := N;
  WriteLn('count after H.Thing := N ', Obj.RefCount);
  H.Unknown := H.Thing;
  WriteLn('count after H.Unknown := H.Thing ', Obj.RefCount);
  N2 := H.Thing;
  WriteLn('N2 = N ', N2 = N, ' count ', Obj.RefCount);
  D := N;
  WriteLn('count after D := N ', Obj.RefCount);
  TakeUnknown(N);
  TakeDispatch(N);
  WriteLn('count after the calls ', Obj.RefCount);
  H.Free;
  WriteLn('count after H.Free ', Obj.RefCount);
  N := nil;
  N2 := nil;
  U := nil;
  I := nil;
  WriteLn('count before D := nil ', Obj.RefCount);
  D := nil;
  WriteLn('done');
end.
(* Output:
nil: TRUE TRUE TRUE
count 1
count after N := IThing(D) 2
count after U := N 3
count after I := N 4
count after H.Thing := N 5
count after H.Unknown := H.Thing 6
N2 = N TRUE count 7
count after D := N 7
const IUnknown FALSE count 7
IDispatch FALSE count 8
count after the calls 7
count after H.Free 5
count before D := nil 1
destroyed
done
*)
