program ClassesStreaming;

{ The streaming of components (TO-DO-PAS "System.Classes for the VCL: The Streaming of Components"): a root with two
  components written to a stream in Delphi's binary format (each byte shown) and read back into another root: an
  integer property in its fewest bytes and not where it is its default, strings in one byte, in UTF-8 and in UTF-16, an
  enumeration's and a set's names, a Boolean, a Double as an 80-bit real, an Int64, a string list's strings, a
  collection's items, a reference to a sibling and an event of the root, each component told Loaded after the whole is
  read; a root written against its ancestor, with only what differs, and read into a copy; a component in a Windows
  resource, with a 16-bit header and a 32-bit one; a stream that is not one of components, an unknown property, and a
  reader's OnError that skips it; a data module with its design size and a component. Its output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Types, System.Classes;

type
  TShade = (shRed, shGreen, shBlue);
  TShades = set of TShade;

  TPart = class(TCollectionItem)
  private
    FCaption: string;
    FWeight: Integer;
  published
    property Caption: string read FCaption write FCaption;
    property Weight: Integer read FWeight write FWeight default 0;
  end;

  TGadget = class(TComponent)
  private
    FCount: Integer;
    FTitle: string;
    FPlace: string;
    FGreeting: string;
    FShade: TShade;
    FShades: TShades;
    FEnabled: Boolean;
    FRatio: Double;
    FBig: Int64;
    FLines: TStrings;
    FParts: TOwnedCollection;
    FBuddy: TGadget;
    FOnPing: TNotifyEvent;
    procedure SetLines(Value: TStrings);
    procedure SetParts(Value: TOwnedCollection);
    procedure SetBuddy(Value: TGadget);
  protected
    procedure Loaded; override;
    procedure Notification(AComponent: TComponent; Operation: TOperation); override;
  public
    constructor Create(AOwner: TComponent); override;
    destructor Destroy; override;
  published
    property Count: Integer read FCount write FCount default 3;
    property Title: string read FTitle write FTitle;
    property Place: string read FPlace write FPlace;
    property Greeting: string read FGreeting write FGreeting;
    property Shade: TShade read FShade write FShade default shRed;
    property Shades: TShades read FShades write FShades;
    property Enabled: Boolean read FEnabled write FEnabled default True;
    property Ratio: Double read FRatio write FRatio;
    property Big: Int64 read FBig write FBig;
    property Lines: TStrings read FLines write SetLines;
    property Parts: TOwnedCollection read FParts write SetParts;
    property Buddy: TGadget read FBuddy write SetBuddy;
    property OnPing: TNotifyEvent read FOnPing write FOnPing;
  end;

  TBox = class(TComponent)
  published
    First: TGadget;
    Second: TGadget;
    procedure Ping(Sender: TObject);
  protected
    procedure GetChildren(Proc: TGetChildProc; Root: TComponent); override;
    procedure Loaded; override;
  end;

  TErrors = class
  public
    procedure ReaderError(Reader: TReader; const Message: string; var Handled: Boolean);
  end;

constructor TGadget.Create(AOwner: TComponent);
begin
  inherited Create(AOwner);
  FCount := 3;
  FEnabled := True;
  FLines := TStringList.Create;
  FParts := TOwnedCollection.Create(Self, TPart);
end;

destructor TGadget.Destroy;
begin
  FParts.Free;
  FLines.Free;
  inherited Destroy;
end;

procedure TGadget.SetLines(Value: TStrings);
begin
  FLines.Assign(Value);
end;

procedure TGadget.SetParts(Value: TOwnedCollection);
begin
  FParts.Assign(Value);
end;

procedure TGadget.SetBuddy(Value: TGadget);
begin
  if FBuddy <> nil then
    FBuddy.RemoveFreeNotification(Self);
  FBuddy := Value;
  if Value <> nil then
    Value.FreeNotification(Self);
end;

procedure TGadget.Loaded;
begin
  Writeln('loaded ', Name, ' loading ', csLoading in ComponentState, ' reading ', csReading in ComponentState);
  inherited Loaded;
end;

procedure TGadget.Notification(AComponent: TComponent; Operation: TOperation);
begin
  inherited Notification(AComponent, Operation);
  if (Operation = opRemove) and (AComponent = FBuddy) then
    FBuddy := nil;
end;

procedure TBox.Ping(Sender: TObject);
begin
  Writeln('ping from ', TComponent(Sender).Name);
end;

{ Its components as its children, as a form's. }
procedure TBox.GetChildren(Proc: TGetChildProc; Root: TComponent);
var
  I: Integer;
begin
  inherited GetChildren(Proc, Root);
  if Root = Self then
    for I := 0 to ComponentCount - 1 do
      Proc(Components[I]);
end;

procedure TBox.Loaded;
begin
  Writeln('loaded ', Name, ' loading ', csLoading in ComponentState);
  inherited Loaded;
end;

procedure TErrors.ReaderError(Reader: TReader; const Message: string; var Handled: Boolean);
begin
  Writeln('OnError: ', Message);
  Handled := True;
end;

{ A stream's bytes in hexadecimal, 16 to a line. }
procedure Dump(Stream: TMemoryStream; Count: Integer);
var
  Bytes: TBytes;
  Line: string;
  I: Integer;
begin
  if Count > Stream.Size then
    Count := Stream.Size;
  SetLength(Bytes, Count);
  if Count > 0 then
    Move(Stream.Memory^, Bytes[0], Count);
  Line := '';
  for I := 0 to Count - 1 do
  begin
    Line := Line + IntToHex(Bytes[I], 2);
    if (I mod 16 = 15) or (I = Count - 1) then
    begin
      Writeln(Line);
      Line := '';
    end
    else
      Line := Line + ' ';
  end;
end;

function CodesOf(const S: string): string;
var
  I: Integer;
begin
  Result := '';
  for I := 1 to Length(S) do
    Result := Result + IntToHex(Ord(S[I]), 4) + ' ';
end;

procedure Show(G: TGadget);
var
  Shade: TShade;
  Shades: string;
  Buddy: string;
  I: Integer;
begin
  Shades := '';
  for Shade := Low(TShade) to High(TShade) do
    if Shade in G.Shades then
      Shades := Shades + IntToStr(Ord(Shade));
  if G.Buddy = nil then
    Buddy := 'nil'
  else
    Buddy := G.Buddy.Name;
  Writeln(G.Name, ': Count ', G.Count, ', Title ', Length(G.Title), ' ', Copy(G.Title, 1, 8), ', Shade ', Ord(G.Shade),
    ', Shades ', Shades, ', Enabled ', G.Enabled, ', Ratio ', G.Ratio:0:3, ', Big ', G.Big);
  Writeln('  Place ', CodesOf(G.Place), ', Greeting ', CodesOf(G.Greeting));
  Writeln('  Lines ', G.Lines.Count, ' ', G.Lines.CommaText, ', Buddy ', Buddy, ', OnPing ', Assigned(G.OnPing));
  for I := 0 to G.Parts.Count - 1 do
    Writeln('  Part ', I, ' ', TPart(G.Parts.Items[I]).Caption, ' ', TPart(G.Parts.Items[I]).Weight);
end;

procedure ShowBox(Box: TBox);
begin
  Writeln('box ', Box.Name, ' components ', Box.ComponentCount, ' fields ', Box.First <> nil, ' ', Box.Second <> nil);
  Show(Box.First);
  Show(Box.Second);
  Writeln('buddy is first ', Box.Second.Buddy = Box.First, ', ping is the box''s ', TMethod(Box.Second.OnPing).Data = Pointer(Box));
end;

procedure WriteBad(Stream: TMemoryStream);
var
  Writer: TWriter;
begin
  Writer := TWriter.Create(Stream, 4096);
  try
    Writer.WriteSignature;
    Writer.WriteStr('TGadget');
    Writer.WriteStr('Lone');
    Writer.WriteStr('Nope');
    Writer.WriteInteger(1);
    Writer.WriteStr('Title');
    Writer.WriteString('kept');
    Writer.WriteListEnd;
    Writer.WriteListEnd;
  finally
    Writer.Free;
  end;
  Stream.Position := 0;
end;

procedure ReadWithOnError(Stream: TMemoryStream);
var
  Reader: TReader;
  Errors: TErrors;
  Read: TComponent;
begin
  Errors := TErrors.Create;
  Reader := TReader.Create(Stream, 4096);
  try
    Reader.OnError := Errors.ReaderError;
    Read := Reader.ReadRootComponent(nil);
    Writeln('read ', Read.ClassName, ' ', Read.Name, ' title ', TGadget(Read).Title);
    Read.Free;
  finally
    Reader.Free;
    Errors.Free;
  end;
end;

procedure ReadInvalid;
var
  Stream: TStringStream;
begin
  Stream := TStringStream.Create('hello');
  try
    try
      Stream.ReadComponent(nil);
    except
      on E: Exception do
        Writeln(E.ClassName, ': ', E.Message);
    end;
  finally
    Stream.Free;
  end;
end;

procedure ReadUnknown(Stream: TMemoryStream);
begin
  try
    Stream.ReadComponent(nil);
  except
    on E: Exception do
      Writeln(E.ClassName, ': ', E.Message);
  end;
end;

procedure DataModules;
var
  Data, Copy: TDataModule;
  Inside: TGadget;
  Stream: TMemoryStream;
begin
  Data := TDataModule.CreateNew(nil);
  Data.Name := 'Data';
  Data.DesignSize := Point(320, 240);
  Data.DesignOffset := Point(10, 0);
  Data.PixelsPerInch := 96;
  Inside := TGadget.Create(Data);
  Inside.Name := 'Inside';
  Inside.Title := 'in';
  Stream := TMemoryStream.Create;
  Stream.WriteComponent(Data);
  Writeln('data module ', Stream.Size);
  Dump(Stream, Stream.Size);
  Copy := TDataModule.CreateNew(nil);
  Stream.Position := 0;
  Stream.ReadComponent(Copy);
  Writeln('copy ', Copy.Name, ' size ', Copy.DesignSize.X, ' ', Copy.DesignSize.Y, ' offset ', Copy.DesignOffset.X, ' ',
    Copy.DesignOffset.Y, ' ppi ', Copy.PixelsPerInch, ' components ', Copy.ComponentCount, ' ', Copy.Components[0].Name);
  Copy.Free;
  Stream.Free;
  Data.Free;
end;

var
  Box, Copy, Third, Fourth: TBox;
  Gadget: TGadget;
  Part: TPart;
  Stream, Descendent, Resource, Bad: TMemoryStream;

begin
  RegisterClasses([TBox, TGadget]);
  Box := TBox.Create(nil);
  Box.Name := 'Box';
  Gadget := TGadget.Create(Box);
  Gadget.Name := 'First';
  Gadget.Title := 'Hello';
  Gadget.Count := 300;
  Gadget.Shade := shBlue;
  Gadget.Shades := [shRed, shBlue];
  Gadget.Enabled := False;
  Gadget.Ratio := 2.5;
  Gadget.Big := 5000000000;
  Gadget.Place := 'Z' + #$FC + 'rich';
  Gadget.Greeting := #$4F60#$597D;
  Gadget.Lines.Add('one');
  Gadget.Lines.Add('two');
  Part := TPart(Gadget.Parts.Add);
  Part.Caption := 'wheel';
  Part.Weight := 4;
  Part := TPart(Gadget.Parts.Add);
  Part.Caption := 'axle';
  Gadget := TGadget.Create(Box);
  Gadget.Name := 'Second';
  Gadget.Count := -5;
  Gadget.Title := StringOfChar('x', 300);
  Gadget.Big := -1;
  Gadget.Ratio := -0.125;
  Gadget.Buddy := Box.First;
  Gadget.OnPing := Box.Ping;
  Writeln('fields ', Box.First <> nil, ' ', Box.Second = Gadget);

  Stream := TMemoryStream.Create;
  Stream.WriteComponent(Box);
  Writeln('written ', Stream.Size);
  Dump(Stream, Stream.Size);

  Copy := TBox.Create(nil);
  Stream.Position := 0;
  Stream.ReadComponent(Copy);
  ShowBox(Copy);
  Copy.Second.OnPing(Copy.Second);

  Copy.Second.Title := 'changed';
  Copy.First.Count := 3;
  Copy.First.Lines.Add('three');
  Descendent := TMemoryStream.Create;
  Descendent.WriteDescendent(Copy, Box);
  Writeln('descendent ', Descendent.Size);
  Dump(Descendent, Descendent.Size);

  Third := TBox.Create(nil);
  Stream.Position := 0;
  Stream.ReadComponent(Third);
  Descendent.Position := 0;
  Descendent.ReadComponent(Third);
  ShowBox(Third);

  Resource := TMemoryStream.Create;
  Resource.WriteComponentRes('TBox', Box);
  Writeln('resource ', Resource.Size);
  Dump(Resource, 32);
  Fourth := TBox.Create(nil);
  Resource.Position := 0;
  Resource.ReadComponentRes(Fourth);
  Writeln('from the resource ', Fourth.First.Title, ' ', Fourth.Second.Count);
  Fourth.Free;
  Resource.Clear;
  Resource.WriteComponentRes('B' + #$F6 + 'x', Box);
  Writeln('resource ', Resource.Size);
  Dump(Resource, 64);
  Fourth := TBox.Create(nil);
  Resource.Position := 0;
  Resource.ReadComponentRes(Fourth);
  Writeln('from the resource ', Fourth.First.Title, ' ', Fourth.Second.Count);
  Fourth.Free;

  ReadInvalid;
  Bad := TMemoryStream.Create;
  WriteBad(Bad);
  ReadUnknown(Bad);
  Bad.Position := 0;
  ReadWithOnError(Bad);

  DataModules;

  Bad.Free;
  Resource.Free;
  Descendent.Free;
  Stream.Free;
  Third.Free;
  Copy.Free;
  Box.Free;
  Writeln('done');
end.

(* Output:
fields TRUE TRUE
written 642
54 50 46 30 04 54 42 6F 78 03 42 6F 78 00 07 54
47 61 64 67 65 74 05 46 69 72 73 74 05 43 6F 75
6E 74 03 2C 01 05 54 69 74 6C 65 06 05 48 65 6C
6C 6F 05 50 6C 61 63 65 14 07 00 00 00 5A C3 BC
72 69 63 68 08 47 72 65 65 74 69 6E 67 12 02 00
00 00 60 4F 7D 59 05 53 68 61 64 65 07 06 73 68
42 6C 75 65 06 53 68 61 64 65 73 0B 05 73 68 52
65 64 06 73 68 42 6C 75 65 00 07 45 6E 61 62 6C
65 64 08 05 52 61 74 69 6F 05 00 00 00 00 00 00
00 A0 00 40 03 42 69 67 13 00 F2 05 2A 01 00 00
00 0D 4C 69 6E 65 73 2E 53 74 72 69 6E 67 73 01
06 03 6F 6E 65 06 03 74 77 6F 00 05 50 61 72 74
73 0E 01 07 43 61 70 74 69 6F 6E 06 05 77 68 65
65 6C 06 57 65 69 67 68 74 02 04 00 01 07 43 61
70 74 69 6F 6E 06 04 61 78 6C 65 00 00 00 00 07
54 47 61 64 67 65 74 06 53 65 63 6F 6E 64 05 43
6F 75 6E 74 02 FB 05 54 69 74 6C 65 0C 2C 01 00
00 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 78 78 78
78 78 78 78 78 78 78 78 78 78 78 78 78 06 53 68
61 64 65 73 0B 00 05 52 61 74 69 6F 05 00 00 00
00 00 00 00 80 FC BF 03 42 69 67 02 FF 05 50 61
72 74 73 0E 00 05 42 75 64 64 79 07 05 46 69 72
73 74 06 4F 6E 50 69 6E 67 07 04 50 69 6E 67 00
00 00
loaded Box loading TRUE
loaded First loading TRUE reading FALSE
loaded Second loading TRUE reading FALSE
box Box components 2 fields TRUE TRUE
First: Count 300, Title 5 Hello, Shade 2, Shades 02, Enabled FALSE, Ratio 2.500, Big 5000000000
  Place 005A 00FC 0072 0069 0063 0068 , Greeting 4F60 597D 
  Lines 2 one,two, Buddy nil, OnPing FALSE
  Part 0 wheel 4
  Part 1 axle 0
Second: Count -5, Title 300 xxxxxxxx, Shade 0, Shades , Enabled TRUE, Ratio -0.125, Big -1
  Place , Greeting 
  Lines 0 , Buddy First, OnPing TRUE
buddy is first TRUE, ping is the box's TRUE
ping from Second
descendent 107
54 50 46 30 F1 04 54 42 6F 78 03 42 6F 78 00 F1
07 54 47 61 64 67 65 74 05 46 69 72 73 74 05 43
6F 75 6E 74 02 03 0D 4C 69 6E 65 73 2E 53 74 72
69 6E 67 73 01 06 03 6F 6E 65 06 03 74 77 6F 06
05 74 68 72 65 65 00 00 00 F1 07 54 47 61 64 67
65 74 06 53 65 63 6F 6E 64 05 54 69 74 6C 65 06
07 63 68 61 6E 67 65 64 00 00 00
loaded Box loading TRUE
loaded First loading TRUE reading FALSE
loaded Second loading TRUE reading FALSE
loaded Box loading TRUE
loaded First loading TRUE reading FALSE
loaded Second loading TRUE reading FALSE
box Box components 2 fields TRUE TRUE
First: Count 3, Title 5 Hello, Shade 2, Shades 02, Enabled FALSE, Ratio 2.500, Big 5000000000
  Place 005A 00FC 0072 0069 0063 0068 , Greeting 4F60 597D 
  Lines 3 one,two,three, Buddy nil, OnPing FALSE
  Part 0 wheel 4
  Part 1 axle 0
Second: Count -5, Title 7 changed, Shade 0, Shades , Enabled TRUE, Ratio -0.125, Big -1
  Place , Greeting 
  Lines 0 , Buddy First, OnPing TRUE
buddy is first TRUE, ping is the box's TRUE
resource 656
FF 0A 00 54 42 4F 58 00 30 10 82 02 00 00 54 50
46 30 04 54 42 6F 78 03 42 6F 78 00 07 54 47 61
loaded Box loading TRUE
loaded First loading TRUE reading FALSE
loaded Second loading TRUE reading FALSE
from the resource Hello -5
resource 710
00 00 00 00 20 00 00 00 FF FF 00 00 FF FF 00 00
00 00 00 00 00 00 00 00 00 00 00 00 00 00 00 00
82 02 00 00 24 00 00 00 FF FF 0A 00 42 00 D6 00
58 00 00 00 00 00 00 00 00 00 09 04 00 00 00 00
loaded Box loading TRUE
loaded First loading TRUE reading FALSE
loaded Second loading TRUE reading FALSE
from the resource Hello -5
EReadError: Invalid stream format
EReadError: Error reading Lone.Nope: Property Nope does not exist
OnError: Error reading Lone.Nope: Property Nope does not exist
loaded Lone loading TRUE reading FALSE
read TGadget Lone title kept
data module 111
54 50 46 30 0B 54 44 61 74 61 4D 6F 64 75 6C 65
04 44 61 74 61 06 48 65 69 67 68 74 03 F0 00 10
48 6F 72 69 7A 6F 6E 74 61 6C 4F 66 66 73 65 74
02 0A 05 57 69 64 74 68 03 40 01 00 07 54 47 61
64 67 65 74 06 49 6E 73 69 64 65 05 54 69 74 6C
65 06 02 69 6E 06 53 68 61 64 65 73 0B 00 03 42
69 67 02 00 05 50 61 72 74 73 0E 00 00 00 00
loaded Inside loading TRUE reading FALSE
copy Data size 320 240 offset 10 0 ppi 0 components 1 Inside
done
*)
