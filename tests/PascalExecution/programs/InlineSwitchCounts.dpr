program InlineSwitchCounts;
{ The switch INLINE OFF decides whether dcc64 37.0 expands an inline routine where it is in force at the routine's
  inline directive, not at the call, as npas takes it since TO-DO-PAS "Native Pascal: An Inline Routine's Const
  Variant Argument Released After the Call": a routine declared inline under INLINE OFF is called, its argument's
  variant kept until the routine ends; one declared under INLINE ON is expanded, its argument's variant released when
  the statement ends, a call of it under INLINE OFF too. Each _AddRef and _Release of the object is written. Written
  for these checks. }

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

function MakeV(const I: IInterface): Variant;
begin
  Result := I;
end;

{$INLINE OFF}
procedure DeclaredOff(const V: Variant); inline;
begin
  Writeln('  in DeclaredOff ', TVarData(V).VType);
end;
{$INLINE ON}

procedure DeclaredOn(const V: Variant); inline;
begin
  Writeln('  in DeclaredOn ', TVarData(V).VType);
end;

procedure Calls;
var
  A: IInterface;
begin
  Writeln('Calls');
  A := NewI('A');
  Writeln(' DeclaredOff(MakeV(A))');
  DeclaredOff(MakeV(A));
  Writeln(' after');
  Writeln(' DeclaredOn(MakeV(A))');
  DeclaredOn(MakeV(A));
  Writeln(' after');
{$INLINE OFF}
  Writeln(' DeclaredOn(MakeV(A)) called under OFF');
  DeclaredOn(MakeV(A));
  Writeln(' after');
{$INLINE ON}
  Writeln(' A := nil');
  A := nil;
  Writeln(' end');
end;

begin
  Calls;
  Writeln('end');
end.

(* Output:
Calls
    addref A 1
 DeclaredOff(MakeV(A))
    addref A 2
  in DeclaredOff 13
 after
 DeclaredOn(MakeV(A))
    addref A 3
  in DeclaredOn 13
    release A 2
 after
 DeclaredOn(MakeV(A)) called under OFF
    addref A 3
  in DeclaredOn 13
    release A 2
 after
 A := nil
    release A 1
 end
    release A 0
    A freed
end
*)
