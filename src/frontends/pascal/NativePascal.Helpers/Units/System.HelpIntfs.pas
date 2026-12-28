unit System.HelpIntfs;

{ Delphi's System.HelpIntfs (TO-DO-PAS "Compile VCL: System.HelpIntfs"): the help system's interfaces, through which an
  application (Vcl.Forms' TApplication) asks for help and help viewers (Vcl.WinHelpViewer, Vcl.HtmlHelpViewer) give it,
  and the help manager between them, made on the first GetHelpSystem or RegisterViewer. A viewer registered is told its
  number (NotifyID, from 1 up) and leaves by IHelpManager.Release; the manager asks the viewers in the order they came.
  A keyword goes to the one viewer that understands it, or, where several do, to the string the help selector picks
  among theirs (the first without a selector); a context to the last extended viewer that understands it, a topic to
  the first; a table of contents, an index or a search to the one viewer that can show it, or to the one the selector
  picks. Hook takes WinHelp's commands: a context, the contents and quitting (each viewer's SoftShutDown) it handles,
  the others go to the first ISpecialWinHelpViewer. What none can show raises EHelpSystemException with System.RTLConsts'
  messages, a keyword with no viewer at all excepted. At the program's end each viewer left is shut down, from the last.
  Written for Native Pascal from the unit's interface and dcc64 37.0's behaviour: nothing in it is copied from Delphi's
  run-time library. The HELP_ constants are Winapi.Windows', as in Delphi's units for Windows. }

interface

uses
  System.SysUtils, System.Classes;

type
  IHelpSelector = interface(IInterface)
    ['{B0FC9358-5F0E-11D3-A3B9-00C04F79AD3A}']
    function SelectKeyword(Keywords: TStrings): Integer;
    function TableOfContents(Contents: TStrings): Integer;
  end;

  IHelpSelector2 = interface(IHelpSelector)
    ['{F65368F4-CA3B-482C-ABD2-3FC23F801D8B}']
    function SelectContext(Viewers: TStrings): Integer;
  end;

  IHelpSystem = interface(IInterface)
    ['{B0FC9353-5F0E-11D3-A3B9-00C04F79AD3A}']
    procedure ShowHelp(const HelpKeyword, HelpFileName: string);
    procedure ShowContextHelp(const ContextID: THelpContext; const HelpFileName: string);
    procedure ShowTableOfContents;
    procedure ShowTopicHelp(const Topic, HelpFileName: string);
    procedure AssignHelpSelector(const Selector: IHelpSelector);
    function Hook(Handle: THandle; const HelpFile: string; Comand: Word; Data: NativeInt): Boolean;
  end;

  IHelpSystem2 = interface(IHelpSystem)
    ['{48C5336E-71E2-4406-A08E-F915FBA5C9D4}']
    function UnderstandsKeyword(const HelpKeyword, HelpFileName: string): Boolean;
  end;

  IHelpSystem3 = interface(IHelpSystem2)
    ['{006A65EE-9A5E-4EB1-828F-A7F1D79DD202}']
    procedure ShowIndex(const Topic, HelpFileName: string);
    procedure ShowSearch(const Topic, HelpFileName: string);
    procedure ShowTopicHelp(const Topic, Anchor, HelpFileName: string); overload;
    function GetFilter: string;
    procedure SetFilter(const Filter: string);
  end;

  ICustomHelpViewer = interface(IInterface)
    ['{B0FC9364-5F0E-11D3-A3B9-00C04F79AD3A}']
    function GetViewerName: string;
    function UnderstandsKeyword(const HelpString: string): Integer;
    function GetHelpStrings(const HelpString: string): TStringList;
    function CanShowTableOfContents: Boolean;
    procedure ShowTableOfContents;
    procedure ShowHelp(const HelpString: string);
    procedure NotifyID(const ViewerID: Integer);
    procedure SoftShutDown;
    procedure ShutDown;
  end;

  IExtendedHelpViewer = interface(ICustomHelpViewer)
    ['{B0FC9366-5F0E-11D3-A3B9-00C04F79AD3A}']
    function UnderstandsTopic(const Topic: string): Boolean;
    procedure DisplayTopic(const Topic: string);
    function UnderstandsContext(const ContextID: THelpContext; const HelpFileName: string): Boolean;
    procedure DisplayHelpByContext(const ContextID: THelpContext; const HelpFileName: string);
  end;

  IExtendedHelpViewer2 = interface(IExtendedHelpViewer)
    ['{DD46A379-569A-46AA-89E5-8AACA764304B}']
    procedure DisplayIndex(const Topic: string);
    procedure DisplaySearch(const Topic: string);
    procedure DisplayTopic(const Topic, Anchor: string); overload;
  end;

  IFilteredHelpViewer = interface(IExtendedHelpViewer2)
    ['{991F8E1A-2E3F-4ACB-91A8-4B9587BBA878}']
    function GetFilter: string;
    procedure SetFilter(const Filter: string);
  end;

  ISpecialWinHelpViewer = interface(IExtendedHelpViewer)
    ['{1A7B2224-1EAE-4313-BAD6-3C32F8F77085}']
    function CallWinHelp(Handle: THandle; const HelpFile: string; Command: Word; Data: NativeUInt): Boolean;
  end;

  IHelpSystemFlags = interface(IExtendedHelpViewer)
    ['{69418F09-5E49-4899-9E13-9FE3C1497566}']
    function GetUseDefaultTopic: Boolean;
    procedure SetUseDefaultTopic(AValue: Boolean);
  end;

  IHelpManager = interface
    ['{6B0CDB05-C30A-414B-99C4-F11CD195385E}']
    function GetHandle: THandle;
    function GetHelpFile: string;
    procedure Release(const ViewerID: Integer);
  end;

  EHelpSystemException = class(Exception);

function RegisterViewer(const newViewer: ICustomHelpViewer; out Manager: IHelpManager): Integer;
function GetHelpSystem(out System: IHelpSystem): Boolean; overload;
function GetHelpSystem(out System: IHelpSystem2): Boolean; overload;
function GetHelpSystem(out System: IHelpSystem3): Boolean; overload;

implementation

uses
  System.RTLConsts;

const
  // WinApi's WinHelp commands that Hook handles itself (Winapi.Windows' HELP_CONTEXT, HELP_QUIT, HELP_CONTENTS and
  // HELP_CONTEXTPOPUP); the others go to a viewer that takes WinHelp's commands.
  CommandContext = 1;
  CommandQuit = 2;
  CommandContents = 3;
  CommandContextPopup = 8;

type
  TViewerEntry = record
    ID: Integer;
    Viewer: ICustomHelpViewer;
  end;
  TViewerEntries = array of TViewerEntry;

  THelpManager = class(TInterfacedObject, IHelpSystem, IHelpSystem2, IHelpSystem3, IHelpManager)
  private
    FViewers: TViewerEntries;
    FNextID: Integer;
    FHelpFile: string;
    FSelector: IHelpSelector;
    function Add(const Viewer: ICustomHelpViewer): Integer;
    function Choose(Names: TStrings): Integer;
    procedure ShutDownViewers;
  public
    { IHelpSystem }
    procedure ShowHelp(const HelpKeyword, HelpFileName: string);
    procedure ShowContextHelp(const ContextID: THelpContext; const HelpFileName: string);
    procedure ShowTableOfContents;
    procedure ShowTopicHelp(const Topic, HelpFileName: string); overload;
    procedure AssignHelpSelector(const Selector: IHelpSelector);
    function Hook(Handle: THandle; const HelpFile: string; Comand: Word; Data: NativeInt): Boolean;
    { IHelpSystem2 }
    function UnderstandsKeyword(const HelpKeyword, HelpFileName: string): Boolean;
    { IHelpSystem3 }
    procedure ShowIndex(const Topic, HelpFileName: string);
    procedure ShowSearch(const Topic, HelpFileName: string);
    procedure ShowTopicHelp(const Topic, Anchor, HelpFileName: string); overload;
    function GetFilter: string;
    procedure SetFilter(const Filter: string);
    { IHelpManager }
    function GetHandle: THandle;
    function GetHelpFile: string;
    procedure Release(const ViewerID: Integer);
  end;

var
  TheManager: THelpManager;
  ManagerHeld: IInterface;

procedure MakeManager;
begin
  if TheManager = nil then
  begin
    TheManager := THelpManager.Create;
    ManagerHeld := TheManager;
  end;
end;

function THelpManager.Add(const Viewer: ICustomHelpViewer): Integer;
var
  Count: Integer;
begin
  Inc(FNextID);
  Count := Length(FViewers);
  SetLength(FViewers, Count + 1);
  FViewers[Count].ID := FNextID;
  FViewers[Count].Viewer := Viewer;
  Result := FNextID;
end;

// The index the selector picks among the names, or -1 for none (no selector).
function THelpManager.Choose(Names: TStrings): Integer;
begin
  if FSelector = nil then
    Result := -1
  else
    Result := FSelector.TableOfContents(Names);
end;

procedure THelpManager.ShutDownViewers;
var
  I: Integer;
  Viewers: TViewerEntries;
begin
  Viewers := FViewers;
  FViewers := nil;
  for I := High(Viewers) downto 0 do
    Viewers[I].Viewer.ShutDown;
end;

procedure THelpManager.ShowHelp(const HelpKeyword, HelpFileName: string);
var
  Viewers: TViewerEntries;
  Understood, Owners: array of ICustomHelpViewer;
  Strings, Found: TStringList;
  I, J, Chosen: Integer;
begin
  FHelpFile := HelpFileName;
  Viewers := FViewers;
  if Viewers = nil then
    Exit;
  for I := 0 to High(Viewers) do
    if Viewers[I].Viewer.UnderstandsKeyword(HelpKeyword) > 0 then
    begin
      SetLength(Understood, Length(Understood) + 1);
      Understood[High(Understood)] := Viewers[I].Viewer;
    end;
  if Understood = nil then
    raise EHelpSystemException.CreateFmt(SNothingFound, [HelpKeyword]);
  if Length(Understood) = 1 then
  begin
    Understood[0].ShowHelp(HelpKeyword);
    Exit;
  end;
  // Several viewers: their strings, each kept with its viewer, one picked by the selector (the first without one).
  Strings := TStringList.Create;
  try
    for I := 0 to High(Understood) do
    begin
      Found := Understood[I].GetHelpStrings(HelpKeyword);
      if Found <> nil then
        try
          for J := 0 to Found.Count - 1 do
          begin
            Strings.Add(Found[J]);
            SetLength(Owners, Length(Owners) + 1);
            Owners[High(Owners)] := Understood[I];
          end;
        finally
          Found.Free;
        end;
    end;
    if FSelector <> nil then
      Chosen := FSelector.SelectKeyword(Strings)
    else
      Chosen := 0;
    if (Chosen >= 0) and (Chosen < Strings.Count) then
      Owners[Chosen].ShowHelp(Strings[Chosen]);
  finally
    Strings.Free;
  end;
end;

procedure THelpManager.ShowContextHelp(const ContextID: THelpContext; const HelpFileName: string);
var
  Viewers: TViewerEntries;
  Extended, Chosen: IExtendedHelpViewer;
  Any: Boolean;
  I: Integer;
begin
  FHelpFile := HelpFileName;
  Viewers := FViewers;
  Any := False;
  Chosen := nil;
  for I := 0 to High(Viewers) do
    if Supports(Viewers[I].Viewer, IExtendedHelpViewer, Extended) then
    begin
      Any := True;
      if Extended.UnderstandsContext(ContextID, HelpFileName) then
        Chosen := Extended;
    end;
  if not Any then
    raise EHelpSystemException.Create(SNoContext);
  if Chosen = nil then
    raise EHelpSystemException.CreateFmt(SNoContextFound, [ContextID]);
  Chosen.DisplayHelpByContext(ContextID, HelpFileName);
end;

procedure THelpManager.ShowTopicHelp(const Topic, HelpFileName: string);
var
  Viewers: TViewerEntries;
  Extended: IExtendedHelpViewer;
  Any: Boolean;
  I: Integer;
begin
  FHelpFile := HelpFileName;
  Viewers := FViewers;
  Any := False;
  for I := 0 to High(Viewers) do
    if Supports(Viewers[I].Viewer, IExtendedHelpViewer, Extended) then
    begin
      Any := True;
      if Extended.UnderstandsTopic(Topic) then
      begin
        Extended.DisplayTopic(Topic);
        Exit;
      end;
    end;
  if not Any then
    raise EHelpSystemException.Create(SNoTopics);
end;

procedure THelpManager.ShowTopicHelp(const Topic, Anchor, HelpFileName: string);
var
  Viewers: TViewerEntries;
  Extended: IExtendedHelpViewer2;
  Any: Boolean;
  I: Integer;
begin
  FHelpFile := HelpFileName;
  Viewers := FViewers;
  Any := False;
  for I := 0 to High(Viewers) do
    if Supports(Viewers[I].Viewer, IExtendedHelpViewer2, Extended) then
    begin
      Any := True;
      if Extended.UnderstandsTopic(Topic) then
      begin
        Extended.DisplayTopic(Topic, Anchor);
        Exit;
      end;
    end;
  if not Any then
    raise EHelpSystemException.Create(SNoTopics);
end;

procedure THelpManager.ShowTableOfContents;
var
  Viewers: TViewerEntries;
  Owners: array of ICustomHelpViewer;
  Names: TStringList;
  I, Chosen: Integer;
begin
  Viewers := FViewers;
  Names := TStringList.Create;
  try
    for I := 0 to High(Viewers) do
      if Viewers[I].Viewer.CanShowTableOfContents then
      begin
        Names.Add(Viewers[I].Viewer.GetViewerName);
        SetLength(Owners, Length(Owners) + 1);
        Owners[High(Owners)] := Viewers[I].Viewer;
      end;
    if (Owners = nil) or (Length(Owners) > 1) and (FSelector = nil) then
      raise EHelpSystemException.Create(SNoTableOfContents);
    if Length(Owners) = 1 then
      Chosen := 0
    else
      Chosen := Choose(Names);
    if (Chosen >= 0) and (Chosen < Length(Owners)) then
      Owners[Chosen].ShowTableOfContents;
  finally
    Names.Free;
  end;
end;

// The extended viewers of the second kind that show an index (Search False) or a search (Search True).
procedure ShowIndexOrSearch(Manager: THelpManager; const Viewers: array of TViewerEntry; const Topic: string; Search: Boolean);
var
  Owners: array of IExtendedHelpViewer2;
  Extended: IExtendedHelpViewer2;
  Names: TStringList;
  I, Chosen: Integer;
begin
  Names := TStringList.Create;
  try
    for I := 0 to High(Viewers) do
      if Supports(Viewers[I].Viewer, IExtendedHelpViewer2, Extended) then
      begin
        Names.Add(Extended.GetViewerName);
        SetLength(Owners, Length(Owners) + 1);
        Owners[High(Owners)] := Extended;
      end;
    if Length(Owners) = 1 then
      Chosen := 0
    else
      Chosen := Manager.Choose(Names);
    if (Chosen < 0) or (Chosen >= Length(Owners)) then
      if Search then
        raise EHelpSystemException.Create(SNoSearch)
      else
        raise EHelpSystemException.Create(SNoIndex);
    if Search then
      Owners[Chosen].DisplaySearch(Topic)
    else
      Owners[Chosen].DisplayIndex(Topic);
  finally
    Names.Free;
  end;
end;

procedure THelpManager.ShowIndex(const Topic, HelpFileName: string);
begin
  FHelpFile := HelpFileName;
  ShowIndexOrSearch(Self, FViewers, Topic, False);
end;

procedure THelpManager.ShowSearch(const Topic, HelpFileName: string);
begin
  FHelpFile := HelpFileName;
  ShowIndexOrSearch(Self, FViewers, Topic, True);
end;

procedure THelpManager.AssignHelpSelector(const Selector: IHelpSelector);
begin
  FSelector := Selector;
end;

function THelpManager.Hook(Handle: THandle; const HelpFile: string; Comand: Word; Data: NativeInt): Boolean;
var
  Viewers: TViewerEntries;
  Special: ISpecialWinHelpViewer;
  I: Integer;
begin
  FHelpFile := HelpFile;
  Result := True;
  case Comand of
    CommandContext, CommandContextPopup:
      ShowContextHelp(THelpContext(Data), HelpFile);
    CommandContents:
      ShowTableOfContents;
    CommandQuit:
      begin
        Viewers := FViewers;
        for I := 0 to High(Viewers) do
          Viewers[I].Viewer.SoftShutDown;
      end;
  else
    Viewers := FViewers;
    for I := 0 to High(Viewers) do
      if Supports(Viewers[I].Viewer, ISpecialWinHelpViewer, Special) then
        Exit(Special.CallWinHelp(Handle, HelpFile, Comand, NativeUInt(Data)));
  end;
end;

function THelpManager.UnderstandsKeyword(const HelpKeyword, HelpFileName: string): Boolean;
var
  Viewers: TViewerEntries;
  I: Integer;
begin
  FHelpFile := HelpFileName;
  Viewers := FViewers;
  for I := 0 to High(Viewers) do
    if Viewers[I].Viewer.UnderstandsKeyword(HelpKeyword) > 0 then
      Exit(True);
  Result := False;
end;

function THelpManager.GetFilter: string;
var
  Viewers: TViewerEntries;
  Filtered: IFilteredHelpViewer;
  I: Integer;
begin
  Viewers := FViewers;
  for I := 0 to High(Viewers) do
    if Supports(Viewers[I].Viewer, IFilteredHelpViewer, Filtered) then
      Exit(Filtered.GetFilter);
  raise EHelpSystemException.Create(hNoFilterViewer);
end;

procedure THelpManager.SetFilter(const Filter: string);
var
  Viewers: TViewerEntries;
  Filtered: IFilteredHelpViewer;
  Any: Boolean;
  I: Integer;
begin
  Viewers := FViewers;
  Any := False;
  for I := 0 to High(Viewers) do
    if Supports(Viewers[I].Viewer, IFilteredHelpViewer, Filtered) then
    begin
      Any := True;
      Filtered.SetFilter(Filter);
    end;
  if not Any then
    raise EHelpSystemException.Create(hNoFilterViewer);
end;

function THelpManager.GetHandle: THandle;
begin
  // dcc64 37.0's gives 0 wherever it was probed: a program without windows, one with a window shown and active and
  // Hook's requests with its handle, and a VCL program with its main form shown (TO-DO-PAS "Native Pascal: The Help
  // Manager's Handle in a Program With Windows").
  Result := 0;
end;

function THelpManager.GetHelpFile: string;
begin
  Result := FHelpFile;
end;

procedure THelpManager.Release(const ViewerID: Integer);
var
  Kept: TViewerEntries;
  I, Count: Integer;
  Found: Boolean;
begin
  // A new array, so that a loop over the old one (a viewer released while it is asked) goes on over what it had.
  SetLength(Kept, Length(FViewers));
  Count := 0;
  Found := False;
  for I := 0 to High(FViewers) do
    if not Found and (FViewers[I].ID = ViewerID) then
      Found := True
    else
    begin
      Kept[Count] := FViewers[I];
      Inc(Count);
    end;
  SetLength(Kept, Count);
  FViewers := Kept;
end;

function RegisterViewer(const newViewer: ICustomHelpViewer; out Manager: IHelpManager): Integer;
begin
  MakeManager;
  Manager := TheManager;
  newViewer.NotifyID(TheManager.Add(newViewer));
  Result := 0;
end;

function GetHelpSystem(out System: IHelpSystem): Boolean;
begin
  MakeManager;
  System := TheManager;
  Result := System <> nil;
end;

function GetHelpSystem(out System: IHelpSystem2): Boolean;
begin
  MakeManager;
  System := TheManager;
  Result := System <> nil;
end;

function GetHelpSystem(out System: IHelpSystem3): Boolean;
begin
  MakeManager;
  System := TheManager;
  Result := System <> nil;
end;

initialization

finalization
  if TheManager <> nil then
  begin
    TheManager.ShutDownViewers;
    TheManager := nil;
    ManagerHeld := nil;
  end;

end.
