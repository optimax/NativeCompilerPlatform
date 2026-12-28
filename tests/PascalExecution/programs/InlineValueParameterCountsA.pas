unit InlineValueParameterCountsA;
{ The unit of InlineValueParameterCounts: its counted class and record types, and inline routines with value parameters
  that the program's calls expand from another unit, as dcc64 37.0 expands them; one the unit calls before its body,
  which that call calls and later calls expand, and one whose address the program takes (TO-DO-PAS "Native Pascal: A
  Called Copy Beside an Inline Routine's Expansions, as dcc64"). }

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

  TM = record
    N: Integer;
    class operator Initialize(out R: TM);
    class operator Finalize(var R: TM);
    class operator Assign(var D: TM; const [ref] S: TM);
  end;

  TRec = record
    N: Integer;
    I: IInterface;
  end;

function NewI(const Name: string): IInterface;
function MakeV(const I: IInterface): Variant;
function MakeR(const I: IInterface): TRec;

procedure UIV(I: IInterface); inline;
procedure UIVU(I: IInterface); inline;
procedure UIVM(I: IInterface); inline;
procedure UVV(V: Variant); inline;
procedure URV(R: TRec); inline;
procedure UMV(M: TM); inline;
procedure UEarly(I: IInterface); inline;
procedure UEarlyCaller(const I: IInterface);
procedure ULate(const I: IInterface);
procedure UAddr(I: IInterface); inline;

implementation

procedure UEarlyCaller(const I: IInterface);
begin
  Writeln(' UEarly(I) before its body'); UEarly(I); Writeln(' after');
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

procedure UIV(I: IInterface);
begin
  Writeln('  in UIV ', I <> nil);
end;

procedure UIVU(I: IInterface);
begin
  Writeln('  in UIVU');
end;

procedure UIVM(I: IInterface);
begin
  I := nil;
  Writeln('  in UIVM');
end;

procedure UVV(V: Variant);
begin
  Writeln('  in UVV ', TVarData(V).VType);
end;

procedure URV(R: TRec);
begin
  Writeln('  in URV ', R.N);
end;

procedure UMV(M: TM);
begin
  Writeln('  in UMV ', M.N);
end;

procedure UEarly(I: IInterface);
begin
  Writeln('  in UEarly ', I <> nil);
end;

procedure ULate(const I: IInterface);
begin
  Writeln(' UEarly(I) after its body'); UEarly(I); Writeln(' after');
end;

procedure UAddr(I: IInterface);
begin
  Writeln('  in UAddr ', I <> nil);
end;

end.
