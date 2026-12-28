program FormResources;

(* Resources of {$R} directives (TO-DO-PAS "npas: Resources of {$R} Directives"): a data module whose form, in text in
  FormResourcesData.dfm, its unit's {$R *.dfm} links as a resource of its class's name, read when it is made
  (TDataModule.Create, through InitInheritedComponent): its components, their properties of each kind, a collection, a
  reference and an event, OnCreate after the reading, each told Loaded; a resource of a resource file, FormResources.res,
  which {$R *.res} links, read by TResourceStream; a resource that is not there. Its output is dcc64's. *)

{$APPTYPE CONSOLE}

{$R *.res}

uses
  System.SysUtils, System.Classes, FormResourcesData;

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
  Shades, Buddy: string;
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
  Writeln(G.Name, ': Count ', G.Count, ', Shade ', Ord(G.Shade), ', Shades ', Shades, ', Enabled ', G.Enabled, ', Ratio ',
    G.Ratio:0:3, ', Big ', G.Big);
  Writeln('  Title ', CodesOf(G.Title));
  Writeln('  Lines ', G.Lines.Count, ' ', G.Lines.CommaText, ', Buddy ', Buddy, ', OnPing ', Assigned(G.OnPing));
  for I := 0 to G.Parts.Count - 1 do
    Writeln('  Part ', I, ' ', TPart(G.Parts.Items[I]).Caption, ' ', TPart(G.Parts.Items[I]).Weight);
end;

procedure ReadGreeting;
var
  Stream: TResourceStream;
  Bytes: TBytes;
begin
  Stream := TResourceStream.Create(HInstance, 'GREETING', PChar(10));
  try
    SetLength(Bytes, Stream.Size);
    Stream.ReadBuffer(Bytes, Stream.Size);
    Writeln('greeting ', Stream.Size, ': ', TEncoding.ASCII.GetString(Bytes));
  finally
    Stream.Free;
  end;
end;

procedure ReadMissing;
var
  Stream: TResourceStream;
begin
  try
    Stream := TResourceStream.Create(HInstance, 'NOSUCHTHING', PChar(10));
    Stream.Free;
  except
    on E: Exception do
      Writeln(E.ClassName, ': ', E.Message);
  end;
end;

var
  Store: TStore;

begin
  Store := TStore.Create(nil);
  Writeln('store ', Store.Name, ' size ', Store.DesignSize.X, ' ', Store.DesignSize.Y, ' fields ', Store.First <> nil, ' ',
    Store.Second <> nil);
  Show(Store.First);
  Show(Store.Second);
  Writeln('buddy is first ', Store.Second.Buddy = Store.First);
  Store.Second.OnPing(Store.Second);
  Store.Free;
  ReadGreeting;
  ReadMissing;
  Writeln('done');
end.

(* Output:
loaded First
loaded Second
created Store with 2 components
store Store size 320 240 fields TRUE TRUE
First: Count 300, Shade 2, Shades 02, Enabled FALSE, Ratio 2.500, Big 5000000000
  Title 0048 0065 006C 006C 006F 002C 0020 0027 0077 006F 0072 006C 0064 0027 0020 0061 006E 0064 0020 006D 006F 0072 0065 
  Lines 2 one,two, Buddy nil, OnPing FALSE
  Part 0 wheel 4
  Part 1 axle 0
Second: Count -5, Shade 0, Shades , Enabled TRUE, Ratio -0.125, Big 255
  Title 005A 00FC 0072 0069 0063 0068 
  Lines 0 , Buddy First, OnPing TRUE
buddy is first TRUE
ping from Second
greeting 26: Hello from a resource file
EResNotFound: Resource NOSUCHTHING not found
done
*)
