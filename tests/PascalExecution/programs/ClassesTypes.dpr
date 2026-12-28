program ClassesTypes;
{ What the VCL names of System.Classes besides its frameworks (TO-DO-PAS "System.Classes for the VCL: Its Types,
  Constants and Small Classes"): the alignments', shift states', help's and shortcuts' types and their sizes and bounds;
  Winapi.Messages' TMessage laid out as Delphi lays it out, and a TWndMethod called with it; TGetStrProc; TList's
  RemoveItem from the end; TThreadList's duplicates; TBits growing, cleared and out of range; TRecall restoring and
  forgetting; TInterfacedPersistent counted as its owner, and not at all without one; IStreamPersist; integers'
  identifiers mapped and registered; InvalidPoint; TResourceStream of a module's resource, of one it lacks, and written;
  TStreamAdapter as COM's IStream. }
{$APPTYPE CONSOLE}

uses
  Winapi.Windows, Winapi.Messages, Winapi.ActiveX, System.SysUtils, System.Types, System.Classes;

type
  TSpot = class(TPersistent)
  private
    FX: Integer;
  public
    procedure Assign(Source: TPersistent); override;
    property X: Integer read FX write FX;
  end;

  THandler = class
    procedure Got(const S: string);
    procedure WndProc(var Message: TMessage);
  end;

  { An owner whose interfaces count, so that its part's count is its own. }
  TCountingOwner = class(TPersistent, IInterface)
  private
    FCount: Integer;
  protected
    function QueryInterface(const IID: TGUID; out Obj): HRESULT; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;

  TPart = class(TInterfacedPersistent)
  private
    FOwner: TPersistent;
  protected
    function GetOwner: TPersistent; override;
  public
    constructor Create(AOwner: TPersistent);
  end;

  TNote = class(TInterfacedObject, IStreamPersist)
    Text: string;
    procedure LoadFromStream(Stream: TStream);
    procedure SaveToStream(Stream: TStream);
  end;

  TLevel = type Integer;

procedure TSpot.Assign(Source: TPersistent);
begin
  if Source is TSpot then
    FX := TSpot(Source).X
  else
    inherited Assign(Source);
end;

procedure THandler.Got(const S: string);
begin
  WriteLn('got ', S);
end;

procedure THandler.WndProc(var Message: TMessage);
begin
  WriteLn('message ', Message.Msg - WM_USER, ' ', Message.WParam, ' ', Message.LParam, ' ', Message.LParamLo, ' ',
    Message.LParamHi);
  Message.Result := 7;
end;

function TCountingOwner.QueryInterface(const IID: TGUID; out Obj): HRESULT;
begin
  if GetInterface(IID, Obj) then
    Result := S_OK
  else
    Result := E_NOINTERFACE;
end;

function TCountingOwner._AddRef: Integer;
begin
  Inc(FCount);
  Result := FCount;
end;

function TCountingOwner._Release: Integer;
begin
  Dec(FCount);
  Result := FCount;
end;

constructor TPart.Create(AOwner: TPersistent);
begin
  inherited Create;
  FOwner := AOwner;
end;

function TPart.GetOwner: TPersistent;
begin
  Result := FOwner;
end;

procedure TNote.LoadFromStream(Stream: TStream);
var
  Bytes: TBytes;
begin
  SetLength(Bytes, Stream.Size - Stream.Position);
  Stream.ReadBuffer(Bytes[0], Length(Bytes));
  Text := TEncoding.UTF8.GetString(Bytes);
end;

procedure TNote.SaveToStream(Stream: TStream);
var
  Bytes: TBytes;
begin
  Bytes := TEncoding.UTF8.GetBytes(Text);
  Stream.WriteBuffer(Bytes[0], Length(Bytes));
end;

const
  Levels: array[0..2] of TIdentMapEntry = ((Value: 0; Name: 'lvLow'), (Value: 5; Name: 'lvMiddle'), (Value: 9; Name: 'lvHigh'));

function LevelToIdent(Int: Integer; var Ident: string): Boolean;
begin
  Result := IntToIdent(Int, Ident, Levels);
end;

function IdentToLevel(const Ident: string; var Int: Integer): Boolean;
begin
  Result := IdentToInt(Ident, Int, Levels);
end;

function Hex(R: HResult): string;
begin
  Result := IntToHex(Cardinal(R), 8);
end;

procedure Types;
var
  Shift: TShiftState;
begin
  WriteLn(SizeOf(TShiftState), ' ', Ord(High(TShiftStateItem)), ' ', SizeOf(TAlignment), ' ', SizeOf(TShortCut), ' ',
    SizeOf(THelpContext), ' ', SizeOf(TBiDiMode));
  WriteLn(Low(TShortCut), ' ', High(TShortCut), ' ', Low(THelpContext), ' ', High(THelpContext));
  WriteLn(Ord(High(TLeftRight)), ' ', Ord(High(TTopBottom)), ' ', Ord(bdRightToLeftReadingOnly), ' ', Ord(htContext),
    ' ', Ord(taVerticalCenter));
  WriteLn(scShift, ' ', scCtrl, ' ', scAlt, ' ', scCommand, ' ', scNone, ' ', scCtrl or Ord('S'));
  Shift := [ssShift, ssCtrl, ssDouble];
  WriteLn(ssCtrl in Shift, ' ', ssAlt in Shift, ' ', Ord(ssHorizontal));
  WriteLn(EOutOfResources.InheritsFrom(EOutOfMemory), ' ', EBitsError.InheritsFrom(Exception), ' ',
    EResNotFound.ClassParent.ClassName);
end;

procedure Messages;
var
  Message: TMessage;
  Handler: THandler;
  Method: TWndMethod;
  Strings: TGetStrProc;
  Children: TGetChildProc;
begin
  WriteLn(SizeOf(TMessage), ' ', NativeInt(@Message.WParam) - NativeInt(@Message), ' ', NativeInt(@Message.LParam) -
    NativeInt(@Message), ' ', NativeInt(@Message.Result) - NativeInt(@Message), ' ', NativeInt(@Message.LParamHi) -
    NativeInt(@Message), ' ', NativeInt(@Message.ResultLo) - NativeInt(@Message), ' ', SizeOf(TDWordFiller));
  Handler := THandler.Create;
  Method := Handler.WndProc;
  Message.Msg := WM_USER + 1;
  Message.WParam := 2;
  Message.LParam := $00030004;
  Message.Result := 0;
  Method(Message);
  WriteLn(Message.Result, ' ', Message.ResultLo, ' ', Message.ResultHi);
  Strings := Handler.Got;
  Strings('text');
  Children := nil;
  WriteLn(Assigned(Children));
  Handler.Free;
end;

procedure Lists;
var
  A, B: Integer;
  List: TList;
  Threads: TThreadList;
begin
  List := TList.Create;
  List.Add(@A);
  List.Add(@B);
  List.Add(@A);
  WriteLn(List.IndexOfItem(@A, TList.TDirection.FromEnd), ' ', List.RemoveItem(@A, TList.TDirection.FromEnd), ' ',
    List.Count, ' ', List.ExtractItem(@B, TList.TDirection.FromBeginning) = @B, ' ', List.Count);
  List.Free;
  Threads := TThreadList.Create;
  Threads.Add(@A);
  Threads.Add(@A);
  WriteLn(Threads.LockList.Count);
  Threads.UnlockList;
  Threads.Duplicates := dupAccept;
  Threads.Add(@A);
  WriteLn(Threads.LockList.Count);
  Threads.UnlockList;
  Threads.Duplicates := dupError;
  try
    Threads.Add(Pointer(42));
    Threads.Add(Pointer(42));
  except
    on E: EListError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  Threads.Remove(@A);
  Threads.RemoveItem(Pointer(42), TList.TDirection.FromEnd);
  WriteLn(Threads.LockList.Count);
  Threads.UnlockList;
  Threads.Clear;
  WriteLn(Threads.LockList.Count);
  Threads.UnlockList;
  Threads.Free;
end;

procedure Bits;
var
  B: TBits;
  I: Integer;
begin
  B := TBits.Create;
  WriteLn(B.Size, ' ', B.OpenBit);
  B[0] := True;
  B[1] := True;
  B[40] := True;
  WriteLn(B.Size, ' ', B[0], ' ', B[2], ' ', B[40], ' ', B.OpenBit);
  for I := 2 to 39 do
    B[I] := True;
  WriteLn(B.OpenBit);
  B.Size := 35;
  B.Size := 70;
  WriteLn(B[34], ' ', B[35], ' ', B[40], ' ', B.OpenBit);
  try
    WriteLn(B[70]);
  except
    on E: EBitsError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    B[-1] := False;
  except
    on E: EBitsError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    B.Size := -1;
  except
    on E: EBitsError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  B.Free;
end;

procedure Persistents;
var
  Spot: TSpot;
  Recall: TRecall;
  Owner: TCountingOwner;
  Part, Alone: TInterfacedPersistent;
  Intf: IInterface;
  Note: TNote;
  Persist: IStreamPersist;
  Stream: TMemoryStream;
begin
  Spot := TSpot.Create;
  Spot.X := 1;
  Recall := TRecall.Create(TSpot.Create, Spot);
  Spot.X := 5;
  WriteLn(TSpot(Recall.Reference).X);
  Recall.Free;
  WriteLn(Spot.X);
  Recall := TRecall.Create(TSpot.Create, Spot);
  Spot.X := 6;
  Recall.Store;
  Spot.X := 8;
  Recall.Free;
  WriteLn(Spot.X);
  Recall := TRecall.Create(TSpot.Create, Spot);
  Spot.X := 9;
  Recall.Forget;
  WriteLn(Recall.Reference = nil);
  Recall.Free;
  WriteLn(Spot.X);
  Spot.Free;

  Owner := TCountingOwner.Create;
  Part := TPart.Create(Owner);
  Intf := Part;
  WriteLn(Owner.FCount);
  Intf := nil;
  WriteLn(Owner.FCount);
  Part.Free;
  Alone := TInterfacedPersistent.Create;
  Intf := Alone;
  WriteLn(Intf._AddRef, ' ', Intf._Release);
  Intf := nil;
  Alone.Free;
  Owner.Free;

  Note := TNote.Create;
  Note.Text := 'saved';
  Persist := Note;
  Stream := TMemoryStream.Create;
  Persist.SaveToStream(Stream);
  Note.Text := '';
  Stream.Position := 0;
  Persist.LoadFromStream(Stream);
  WriteLn(Note.Text, ' ', Stream.Size, ' ', Supports(Note, IStreamPersist));
  Stream.Free;
  Persist := nil;
end;

procedure Idents;
var
  Int: Integer;
  Ident: string;
  ToIdent: TIntToIdent;
  ToInt: TIdentToInt;
begin
  WriteLn(IdentToInt('LVMIDDLE', Int, Levels), ' ', Int, ' ', IdentToInt('lvNone', Int, Levels), ' ', Int);
  WriteLn(IntToIdent(9, Ident, Levels), ' ', Ident, ' ', IntToIdent(4, Ident, Levels), ' ', Ident);
  WriteLn(Assigned(FindIntToIdent(TypeInfo(TLevel))));
  RegisterIntegerConsts(TypeInfo(TLevel), IdentToLevel, LevelToIdent);
  ToIdent := FindIntToIdent(TypeInfo(TLevel));
  ToInt := FindIdentToInt(TypeInfo(TLevel));
  WriteLn(ToIdent(0, Ident), ' ', Ident, ' ', ToInt('lvhigh', Int), ' ', Int);
  UnregisterIntegerConsts(TypeInfo(TLevel), IdentToLevel, LevelToIdent);
  WriteLn(Assigned(FindIntToIdent(TypeInfo(TLevel))), ' ', Assigned(FindIdentToInt(TypeInfo(TLevel))));
  WriteLn(InvalidPoint(-1, -1), ' ', InvalidPoint(0, 0), ' ', InvalidPoint(-1, 0), ' ', InvalidPoint(Point(-1, -1)), ' ',
    InvalidPoint(SmallPoint(-1, -1)), ' ', InvalidPoint(SmallPoint(-1, 2)));
end;

procedure Resources;
var
  Stream: TResourceStream;
  Key: array[0..14] of WideChar;
  Kernel: THandle;
begin
  Kernel := GetModuleHandle('kernel32.dll');
  Stream := TResourceStream.CreateFromID(Kernel, 1, PChar(16));
  Stream.Position := 6;
  Stream.ReadBuffer(Key, SizeOf(Key));
  WriteLn(string(Key), ' ', Stream.Size > 100);
  try
    Stream.Write(Key, 2);
  except
    on E: EStreamError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  Stream.Free;
  try
    TResourceStream.Create(HInstance, 'NOSUCHTHING', RT_RCDATA);
  except
    on E: EResNotFound do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    TResourceStream.CreateFromID(HInstance, 4321, RT_RCDATA);
  except
    on E: EResNotFound do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end;

procedure Adapters;
var
  Memory, Other: TMemoryStream;
  Adapter: IStream;
  Bytes: array[0..4] of Byte;
  Count: FixedUInt;
  Position, Read, Written: LargeUInt;
  Stat: TStatStg;
  Clone: IStream;
begin
  Memory := TMemoryStream.Create;
  Adapter := TStreamAdapter.Create(Memory, soOwned);
  Bytes[0] := 10; Bytes[1] := 20; Bytes[2] := 30; Bytes[3] := 40; Bytes[4] := 50;
  WriteLn(Hex(Adapter.Write(@Bytes, 5, @Count)), ' ', Count, ' ', Memory.Size);
  WriteLn(Hex(Adapter.Seek(1, STREAM_SEEK_SET, Position)), ' ', Position);
  FillChar(Bytes, SizeOf(Bytes), 0);
  WriteLn(Hex(Adapter.Read(@Bytes, 3, @Count)), ' ', Count, ' ', Bytes[0], ' ', Bytes[2]);
  WriteLn(Hex(Adapter.Read(@Bytes, 5, @Count)), ' ', Count);
  WriteLn(Hex(Adapter.Seek(-2, STREAM_SEEK_END, Position)), ' ', Position);
  WriteLn(Hex(Adapter.Seek(0, 7, Position)));
  WriteLn(Hex(Adapter.Stat(Stat, STATFLAG_NONAME)), ' ', Stat.dwType, ' ', Stat.cbSize, ' ', Stat.grfMode, ' ',
    Stat.grfLocksSupported);
  WriteLn(Hex(Adapter.SetSize(8)), ' ', Memory.Size);
  Other := TMemoryStream.Create;
  Adapter.Seek(0, STREAM_SEEK_SET, Position);
  WriteLn(Hex(Adapter.CopyTo(TStreamAdapter.Create(Other), 4, Read, Written)), ' ', Read, ' ', Written, ' ', Other.Size);
  WriteLn(Hex(Adapter.Commit(0)), ' ', Hex(Adapter.Revert), ' ', Hex(Adapter.LockRegion(0, 1, LOCK_WRITE)), ' ',
    Hex(Adapter.UnlockRegion(0, 1, LOCK_WRITE)), ' ', Hex(Adapter.Clone(Clone)), ' ', Clone = nil);
  WriteLn(Hex(Adapter.Read(nil, 1, nil)));
  Other.Free;
  Adapter := nil;
end;

begin
  Types;
  Messages;
  Lists;
  Bits;
  Persistents;
  Idents;
  Resources;
  Adapters;
end.

(* Output:
2 10 1 2 4 1
0 65535 -2147483647 2147483647
1 1 3 1 2
8192 16384 32768 4096 0 16467
TRUE FALSE 10
TRUE TRUE Exception
32 8 16 24 18 24 4
message 1 2 196612 4 3
7 7 0
got text
FALSE
2 2 2 TRUE 1
1
2
EListError: List does not allow duplicates ($02A)
1
0
0 0
41 TRUE FALSE TRUE 2
41
TRUE TRUE TRUE 41
EBitsError: Bits index out of range
EBitsError: Bits index out of range
EBitsError: Bits index out of range
5
1
6
TRUE
9
2
1
-1 -1
saved 5 TRUE
TRUE 5 FALSE 5
TRUE lvHigh FALSE lvHigh
FALSE
TRUE lvLow TRUE 9
FALSE FALSE
TRUE FALSE FALSE TRUE TRUE FALSE
VS_VERSION_INFO TRUE
EStreamError: Can't write to a read-only resource stream
EResNotFound: Resource NOSUCHTHING not found
EResNotFound: Resource 4321 not found
00000000 5 5
00000000 1
00000000 3 20 40
00000000 1
00000000 3
80030001
00000000 2 5 0 1
00000000 8
00000000 4 4 4
00000000 80030102 80030001 80030001 80004001 TRUE
80030009
*)
