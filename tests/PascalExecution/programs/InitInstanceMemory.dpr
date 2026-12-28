program InitInstanceMemory;
{ Objects in memory of a class's own, as dcc64 37.0 makes and frees them (TO-DO-PAS "Native Pascal: A Constructor Calling Its
  Class's NewInstance, as Delphi"; Documents/architecture/object-model-v1-draft.md, section 6.5, part C): NewInstance as
  InitInstance of GetMem's memory filled with a pattern before, its fields zero after (a string, an interface, a dynamic array
  of interfaces, an Int64) and a managed record's Initialize run once, FreeInstance as CleanupInstance and FreeMem, each field
  ended once (the record's Finalize, the interfaces' objects destroyed, the string released, its count read on a copy); memory
  of a heap of the class's own (HeapCreate, as Winapi.GDIPAPI's TGdiplusBase takes GDI+'s); a class that overrides only
  NewInstance, TObject's FreeInstance giving GetMem's memory back, and one that overrides only FreeInstance, FreeMem giving
  back what TObject's NewInstance took, each object's fields begun and ended once; and InitInstance writing nothing past
  InstanceSize, a TInterfacedObject's interface usable in the object it begins, its count 0. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TMark = record
    Value: Integer;
    class operator Initialize(out Dest: TMark);
    class operator Finalize(var Dest: TMark);
  end;

  INote = interface
    ['{9D4E5F60-7182-4394-A5B6-CD7E8F901234}']
    function Text: string;
  end;

  TNote = class(TInterfacedObject, INote)
  public
    FText: string;
    constructor Create(const AText: string);
    destructor Destroy; override;
    function Text: string;
  end;

  TOwnMemory = class
  public
    S: string;
    Note: INote;
    Items: TArray<INote>;
    Mark: TMark;
    Number: Int64;
    class function NewInstance: TObject; override;
    procedure FreeInstance; override;
    constructor Create(const AText: string);
    destructor Destroy; override;
  end;

  THeaped = class
  public
    S: string;
    Mark: TMark;
    class var Heap: THandle;
    class function NewInstance: TObject; override;
    procedure FreeInstance; override;
  end;

  TOnlyNew = class
  public
    S: string;
    Mark: TMark;
    class function NewInstance: TObject; override;
  end;

  TOnlyFree = class
  public
    S: string;
    Mark: TMark;
    procedure FreeInstance; override;
  end;

  TSized = class(TInterfacedObject, INote)
  public
    A, B: Int64;
    Mark: TMark;
    function Text: string;
  end;

function HeapCreate(Options: Cardinal; InitialSize, MaximumSize: NativeUInt): THandle; stdcall; external 'kernel32.dll';
function HeapDestroy(Heap: THandle): LongBool; stdcall; external 'kernel32.dll';
function HeapAlloc(Heap: THandle; Flags: Cardinal; Bytes: NativeUInt): Pointer; stdcall; external 'kernel32.dll';
function HeapFree(Heap: THandle; Flags: Cardinal; Memory: Pointer): LongBool; stdcall; external 'kernel32.dll';

var
  Begun, Ended, Filled: Integer;

class operator TMark.Initialize(out Dest: TMark);
begin
  Inc(Begun);
  Dest.Value := 100 + Begun;
  WriteLn('Mark begun ', Dest.Value);
end;

class operator TMark.Finalize(var Dest: TMark);
begin
  Inc(Ended);
  WriteLn('Mark ended ', Dest.Value);
end;

constructor TNote.Create(const AText: string);
begin
  FText := AText;
end;

destructor TNote.Destroy;
begin
  WriteLn('Note destroyed ', FText);
  inherited;
end;

function TNote.Text: string;
begin
  Result := FText;
end;

{ Whether Size bytes at P are all B. }
function AllAre(P: PByte; Size: Integer; B: Byte): Boolean;
var
  I: Integer;
begin
  for I := 0 to Size - 1 do
    if P[I] <> B then
      Exit(False);
  Result := True;
end;

class function TOwnMemory.NewInstance: TObject;
var
  P: Pointer;
begin
  GetMem(P, InstanceSize);
  FillChar(P^, InstanceSize, $AB);
  Inc(Filled);
  Result := InitInstance(P);
  WriteLn('TOwnMemory.NewInstance ', Result = TObject(P), ' ', TOwnMemory(Result).S = '', ' ', TOwnMemory(Result).Note = nil, ' ',
    Length(TOwnMemory(Result).Items), ' ', TOwnMemory(Result).Mark.Value, ' ', TOwnMemory(Result).Number, ' ', Result.ClassName);
end;

procedure TOwnMemory.FreeInstance;
begin
  WriteLn('TOwnMemory.FreeInstance ', S);
  CleanupInstance;
  WriteLn('cleaned');
  FreeMem(Pointer(Self));
end;

constructor TOwnMemory.Create(const AText: string);
begin
  S := AText + '!';
  Note := TNote.Create('field');
  SetLength(Items, 2);
  Items[0] := TNote.Create('item0');
  Items[1] := TNote.Create('item1');
  Number := 42;
end;

destructor TOwnMemory.Destroy;
begin
  WriteLn('TOwnMemory.Destroy ', S, ' ', Number);
  inherited;
end;

class function THeaped.NewInstance: TObject;
var
  P: Pointer;
begin
  P := HeapAlloc(Heap, 0, InstanceSize);
  FillChar(P^, InstanceSize, $CD);
  Result := InitInstance(P);
  WriteLn('THeaped.NewInstance ', THeaped(Result).S = '', ' ', THeaped(Result).Mark.Value);
end;

procedure THeaped.FreeInstance;
begin
  WriteLn('THeaped.FreeInstance ', S);
  CleanupInstance;
  WriteLn('given back ', HeapFree(Heap, 0, Pointer(Self)));
end;

class function TOnlyNew.NewInstance: TObject;
var
  P: Pointer;
begin
  GetMem(P, InstanceSize);
  FillChar(P^, InstanceSize, $EF);
  Result := InitInstance(P);
  WriteLn('TOnlyNew.NewInstance ', TOnlyNew(Result).S = '', ' ', TOnlyNew(Result).Mark.Value);
end;

procedure TOnlyFree.FreeInstance;
begin
  WriteLn('TOnlyFree.FreeInstance ', S);
  CleanupInstance;
  FreeMem(Pointer(Self));
end;

function TSized.Text: string;
begin
  Result := IntToStr(A + B);
end;

var
  Own: TOwnMemory;
  Kept: string;
  Heaped: THeaped;
  OnlyNew: TOnlyNew;
  OnlyFree: TOnlyFree;
  P: PByte;
  Size: Integer;
  Sized: TSized;
  Note: INote;
begin
  WriteLn('-- own memory');
  Own := TOwnMemory.Create(IntToStr(7));
  Kept := Own.S;
  WriteLn('created ', Own.S, ' ', Own.Note.Text, ' ', Own.Items[1].Text, ' ', Own.Mark.Value, ' refs ', StringRefCount(Kept));
  Own.Free;
  WriteLn('freed refs ', StringRefCount(Kept), ' begun ', Begun, ' ended ', Ended);
  WriteLn('-- own heap');
  THeaped.Heap := HeapCreate(0, 0, 0);
  Heaped := THeaped.Create;
  Heaped.S := 'heaped' + IntToStr(1);
  Heaped.Free;
  WriteLn('heap destroyed ', HeapDestroy(THeaped.Heap), ' begun ', Begun, ' ended ', Ended);
  WriteLn('-- only NewInstance');
  OnlyNew := TOnlyNew.Create;
  OnlyNew.S := 'onlynew' + IntToStr(2);
  Kept := OnlyNew.S;
  OnlyNew.Free;
  WriteLn('freed refs ', StringRefCount(Kept), ' begun ', Begun, ' ended ', Ended);
  WriteLn('-- only FreeInstance');
  OnlyFree := TOnlyFree.Create;
  OnlyFree.S := 'onlyfree' + IntToStr(3);
  Kept := OnlyFree.S;
  WriteLn('made ', OnlyFree.Mark.Value);
  OnlyFree.Free;
  WriteLn('freed refs ', StringRefCount(Kept), ' begun ', Begun, ' ended ', Ended);
  WriteLn('-- InstanceSize');
  Size := TSized.InstanceSize;
  GetMem(P, Size + 32);
  FillChar(P^, Size + 32, $5A);
  Sized := TSized(TSized.InitInstance(P));
  WriteLn('past the end untouched ', AllAre(P + Size, 32, $5A), ' ', Sized.A, ' ', Sized.RefCount, ' ', Sized.Mark.Value);
  Sized.A := 2;
  Sized.B := 3;
  Note := Sized;
  Note._AddRef;
  WriteLn('as interface ', Note.Text, ' ', Sized.RefCount);
  Note := nil;
  WriteLn('count ', Sized.RefCount);
  Sized.CleanupInstance;
  WriteLn('cleaned past the end untouched ', AllAre(P + Size, 32, $5A));
  FreeMem(P);
  WriteLn('begun ', Begun, ' ended ', Ended, ' filled ', Filled);
end.

(* Output:
-- own memory
Mark begun 101
TOwnMemory.NewInstance TRUE TRUE TRUE 0 101 0 TOwnMemory
created 7! field item1 101 refs 2
TOwnMemory.Destroy 7! 42
TOwnMemory.FreeInstance 7!
Mark ended 101
Note destroyed item0
Note destroyed item1
Note destroyed field
cleaned
freed refs 1 begun 1 ended 1
-- own heap
Mark begun 102
THeaped.NewInstance TRUE 102
THeaped.FreeInstance heaped1
Mark ended 102
given back TRUE
heap destroyed TRUE begun 2 ended 2
-- only NewInstance
Mark begun 103
TOnlyNew.NewInstance TRUE 103
Mark ended 103
freed refs 1 begun 3 ended 3
-- only FreeInstance
Mark begun 104
made 104
TOnlyFree.FreeInstance onlyfree3
Mark ended 104
freed refs 1 begun 4 ended 4
-- InstanceSize
Mark begun 105
past the end untouched TRUE 0 0 105
as interface 5 2
count 1
Mark ended 105
cleaned past the end untouched TRUE
begun 5 ended 5 filled 1
*)
