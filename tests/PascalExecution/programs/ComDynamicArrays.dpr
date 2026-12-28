program ComDynamicArrays;

{$APPTYPE CONSOLE}

{ A COM interface method's dynamic array parameter by value or const (TO-DO-PAS "Compile VCL: IFileDialog.SetFileTypes
  Given the VCL's Dynamic Array"): passed as its first element's address, nil for a nil or empty array, as Delphi and
  external routines pass it, for stdcall, safecall, default nil, property writers, records and TArray<T>, and for
  Winapi.ShlObj's IFileDialog.SetFileTypes with TComdlgFilterSpecArray (both a raw COM table and Windows' own
  CLSID_FileOpenDialog). The output is dcc64 37.0's. }

uses
  Winapi.Windows, Winapi.ActiveX, Winapi.ShlObj;

type
  TIntArr = array of Integer;
  TIntMatrix = array of TIntArr;

  TPair = record
    A, B: Integer;
  end;
  PPair = ^TPair;
  TPairArr = array of TPair;

  IArrCom = interface(IUnknown)
    ['{A4E1B2C3-9D8E-4F70-8123-456789ABCDEF}']
    function SumVal(Count: Integer; A: TIntArr): Integer; stdcall;
    function SumConst(Count: Integer; const A: TIntArr): Integer; stdcall;
    function SumGeneric(Count: Integer; A: TArray<Integer>): Integer; stdcall;
    function SumRec(Count: Integer; A: TPairArr): Integer; stdcall;
    function SumDefault(Count: Integer; A: TIntArr = nil): Integer; stdcall;
    function SumSafe(Count: Integer; A: TIntArr): Integer; safecall;
    procedure SetItems(A: TIntArr); stdcall;
    property Items: TIntArr write SetItems;
  end;

  TArrTable = record
    QI, AddRef, Release: Pointer;
    SumVal, SumConst, SumGeneric, SumRec, SumDefault, SumSafe, SetItems: Pointer;
  end;
  PArrTable = ^TArrTable;
  TArrObj = record
    Table: PArrTable;
    Count: Integer;
    LastItem: Integer;
  end;
  PArrObj = ^TArrObj;

  TMockDialogTable = record
    QI, AddRef, Release: Pointer;
    Show, SetFileTypes: Pointer;
  end;
  PMockDialogTable = ^TMockDialogTable;
  TMockDialogObj = record
    Table: PMockDialogTable;
    Count: Integer;
  end;
  PMockDialogObj = ^TMockDialogObj;

var
  LastPtr: Pointer;

function RawQI(Self: Pointer; const IID: TGUID; out Obj): HResult; stdcall;
begin
  Pointer(Obj) := nil;
  Result := E_NOINTERFACE;
end;

function RawAddRef(Self: Pointer): Integer; stdcall;
begin
  Inc(PArrObj(Self)^.Count);
  Result := PArrObj(Self)^.Count;
end;

function RawRelease(Self: Pointer): Integer; stdcall;
begin
  Dec(PArrObj(Self)^.Count);
  Result := PArrObj(Self)^.Count;
end;

function RawSumInt(Self: Pointer; Count: Integer; P: PInteger): Integer; stdcall;
var
  I: Integer;
begin
  LastPtr := P;
  if P = nil then
  begin
    Result := -1;
    Exit;
  end;
  Result := 0;
  for I := 0 to Count - 1 do
  begin
    Inc(Result, P^);
    Inc(P);
  end;
end;

function RawSumRec(Self: Pointer; Count: Integer; P: PPair): Integer; stdcall;
var
  I: Integer;
begin
  LastPtr := P;
  if P = nil then
  begin
    Result := -1;
    Exit;
  end;
  Result := 0;
  for I := 0 to Count - 1 do
  begin
    Inc(Result, P^.A * 10 + P^.B);
    Inc(P);
  end;
end;

function RawSumSafe(Self: Pointer; Count: Integer; P: PInteger; out Res: Integer): HResult; stdcall;
begin
  Res := RawSumInt(Self, Count, P);
  Result := S_OK;
end;

procedure RawSetItems(Self: Pointer; P: PInteger); stdcall;
begin
  LastPtr := P;
  if P = nil then
    PArrObj(Self)^.LastItem := -1
  else
    PArrObj(Self)^.LastItem := P^;
end;

function MockShow(Self: Pointer; hwndOwner: HWND): HRESULT; stdcall;
begin
  Result := S_OK;
end;

function MockSetFileTypes(Self: Pointer; cFileTypes: Cardinal; rgFilterSpec: PComdlgFilterSpec): HRESULT; stdcall;
var
  I: Cardinal;
  P: PComdlgFilterSpec;
begin
  if rgFilterSpec = nil then
    WriteLn('mock ', cFileTypes, ' nil')
  else
  begin
    Write('mock ', cFileTypes);
    P := rgFilterSpec;
    for I := 0 to cFileTypes - 1 do
    begin
      Write(' [', P^.pszName, '|', P^.pszSpec, ']');
      Inc(P);
    end;
    WriteLn;
  end;
  Result := S_OK;
end;

procedure Attach(out Intf; P: Pointer);
begin
  Pointer(Intf) := P;
end;

function MakeArr(Base: Integer): TIntArr;
begin
  SetLength(Result, 3);
  Result[0] := Base;
  Result[1] := Base + 1;
  Result[2] := Base + 2;
end;

var
  Tbl: TArrTable;
  Obj: TArrObj;
  R: IArrCom;
  A, Empty: TIntArr;
  G: TArray<Integer>;
  Pairs, EmptyPairs: TPairArr;
  Matrix: TIntMatrix;
  I, Total: Integer;
  MockTbl: TMockDialogTable;
  MockObj: TMockDialogObj;
  MockDlg, RealDlg: IFileDialog;
  Specs, EmptySpecs: TComdlgFilterSpecArray;
  Idx: Cardinal;
  HR: HRESULT;
begin
  Tbl.QI := @RawQI;
  Tbl.AddRef := @RawAddRef;
  Tbl.Release := @RawRelease;
  Tbl.SumVal := @RawSumInt;
  Tbl.SumConst := @RawSumInt;
  Tbl.SumGeneric := @RawSumInt;
  Tbl.SumRec := @RawSumRec;
  Tbl.SumDefault := @RawSumInt;
  Tbl.SumSafe := @RawSumSafe;
  Tbl.SetItems := @RawSetItems;
  Obj.Table := @Tbl;
  Obj.Count := 1;
  Obj.LastItem := 0;
  Attach(R, @Obj);

  A := [10, 20, 30];
  Empty := nil;
  WriteLn('val ', R.SumVal(3, A), ' same ', LastPtr = @A[0]);
  WriteLn('val nilvar ', R.SumVal(0, Empty), ' nillit ', R.SumVal(0, nil));
  SetLength(Empty, 0);
  WriteLn('val zero ', R.SumVal(0, Empty), ' emptyctor ', R.SumVal(0, []));
  WriteLn('val ctor ', R.SumVal(3, [7, 8, 9]));
  WriteLn('val func ', R.SumVal(3, MakeArr(10)));

  Total := 0;
  for I := 1 to 3 do
    Inc(Total, R.SumVal(3, MakeArr(I * 10)));
  WriteLn('val loop ', Total);

  SetLength(Matrix, 2);
  Matrix[0] := [1, 2];
  Matrix[1] := [100, 200];
  WriteLn('val matrix ', R.SumVal(2, Matrix[1]), ' same ', LastPtr = @Matrix[1][0]);

  WriteLn('const ', R.SumConst(3, A), ' same ', LastPtr = @A[0]);
  WriteLn('const nil ', R.SumConst(0, nil), ' zero ', R.SumConst(0, Empty), ' emptyctor ', R.SumConst(0, []));
  WriteLn('const ctor ', R.SumConst(3, [4, 5, 6]));

  G := [2, 4, 6, 8];
  WriteLn('generic ', R.SumGeneric(4, G), ' empty ', R.SumGeneric(0, nil));

  SetLength(Pairs, 2);
  Pairs[0].A := 1; Pairs[0].B := 2;
  Pairs[1].A := 3; Pairs[1].B := 4;
  EmptyPairs := nil;
  WriteLn('rec ', R.SumRec(2, Pairs), ' same ', LastPtr = @Pairs[0], ' empty ', R.SumRec(0, EmptyPairs));

  WriteLn('default ', R.SumDefault(0), ' given ', R.SumDefault(3, A));
  WriteLn('safecall ', R.SumSafe(3, A), ' empty ', R.SumSafe(0, nil));

  R.Items := A;
  WriteLn('prop ', Obj.LastItem, ' same ', LastPtr = @A[0]);
  R.Items := nil;
  WriteLn('prop nil ', Obj.LastItem);
  R := nil;

  MockTbl.QI := @RawQI;
  MockTbl.AddRef := @RawAddRef;
  MockTbl.Release := @RawRelease;
  MockTbl.Show := @MockShow;
  MockTbl.SetFileTypes := @MockSetFileTypes;
  MockObj.Table := @MockTbl;
  MockObj.Count := 1;
  Attach(MockDlg, @MockObj);

  SetLength(Specs, 2);
  Specs[0].pszName := 'Text files';
  Specs[0].pszSpec := '*.txt';
  Specs[1].pszName := 'All files';
  Specs[1].pszSpec := '*.*';
  EmptySpecs := nil;
  MockDlg.SetFileTypes(Length(Specs), Specs);
  MockDlg.SetFileTypes(0, EmptySpecs);
  MockDlg.SetFileTypes(0, nil);
  MockDlg := nil;

  CoInitialize(nil);
  try
    HR := CoCreateInstance(CLSID_FileOpenDialog, nil, CLSCTX_INPROC_SERVER, IFileDialog, RealDlg);
    WriteLn('real create ', HR = S_OK);
    if HR = S_OK then
    begin
      HR := RealDlg.SetFileTypes(Length(Specs), Specs);
      WriteLn('real set ', HR = S_OK);
      HR := RealDlg.SetFileTypeIndex(2);
      WriteLn('real setidx ', HR = S_OK);
      Idx := 0;
      HR := RealDlg.GetFileTypeIndex(Idx);
      WriteLn('real getidx ', HR = S_OK, ' ', Idx);
      RealDlg := nil;
    end;
  finally
    CoUninitialize;
  end;
end.

(* Output:
val 60 same TRUE
val nilvar -1 nillit -1
val zero -1 emptyctor -1
val ctor 24
val func 33
val loop 189
val matrix 300 same TRUE
const 60 same TRUE
const nil -1 zero -1 emptyctor -1
const ctor 15
generic 20 empty -1
rec 46 same TRUE empty -1
default -1 given 60
safecall 60 empty -1
prop 10 same TRUE
prop nil -1
mock 2 [Text files|*.txt] [All files|*.*]
mock 0 nil
mock 0 nil
real create TRUE
real set TRUE
real setidx TRUE
real getidx TRUE 2
*)
