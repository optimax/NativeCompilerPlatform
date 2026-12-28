program HelpSystem;
{ System.HelpIntfs (TO-DO-PAS "Compile VCL: System.HelpIntfs"), as Vcl.Forms and the help viewers use it: the help system
  made on its first use, with no viewer (a keyword ignored, a context, a topic and the contents refused); viewers
  registered and told their numbers; a keyword shown by the one viewer that understands it, by the first of several
  viewers' strings or by the one a help selector picks; a context shown by the last extended viewer that understands
  it, a topic by the first; the contents, an index and a search shown by the one viewer that can, or by the one a
  selector picks, refused without one; WinHelp's commands through Hook, the special viewer's for the others; the help
  file each request names; a viewer released, one registered twice, an unknown number released. Every viewer is
  released before the end, as Delphi 13's help manager fails when it shuts viewers down at the program's end. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, System.HelpIntfs;

type
  TBasicViewer = class(TInterfacedObject, ICustomHelpViewer)
  public
    Name: string;
    Keywords: Integer;
    Contents: Boolean;
    ID: Integer;
    Manager: IHelpManager;
    constructor Create(const AName: string; AKeywords: Integer; AContents: Boolean);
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

  TExtViewer = class(TBasicViewer, IExtendedHelpViewer, IExtendedHelpViewer2, ISpecialWinHelpViewer)
  public
    Context: THelpContext;
    Topic: string;
    function UnderstandsTopic(const Topic: string): Boolean;
    procedure DisplayTopic(const Topic: string); overload;
    function UnderstandsContext(const ContextID: THelpContext; const HelpFileName: string): Boolean;
    procedure DisplayHelpByContext(const ContextID: THelpContext; const HelpFileName: string);
    procedure DisplayIndex(const Topic: string);
    procedure DisplaySearch(const Topic: string);
    procedure DisplayTopic(const Topic, Anchor: string); overload;
    function CallWinHelp(Handle: THandle; const HelpFile: string; Command: Word; Data: NativeUInt): Boolean;
  end;

  TSelector = class(TInterfacedObject, IHelpSelector)
    function SelectKeyword(Keywords: TStrings): Integer;
    function TableOfContents(Contents: TStrings): Integer;
  end;

constructor TBasicViewer.Create(const AName: string; AKeywords: Integer; AContents: Boolean);
begin
  inherited Create;
  Name := AName; Keywords := AKeywords; Contents := AContents;
end;

function TBasicViewer.GetViewerName: string;
begin
  Writeln('  ', Name, '.GetViewerName');
  Result := Name + 'View';
end;

function TBasicViewer.UnderstandsKeyword(const HelpString: string): Integer;
begin
  Writeln('  ', Name, '.UnderstandsKeyword(', HelpString, ') = ', Keywords);
  Result := Keywords;
end;

function TBasicViewer.GetHelpStrings(const HelpString: string): TStringList;
var
  I: Integer;
begin
  Writeln('  ', Name, '.GetHelpStrings(', HelpString, ')');
  Result := TStringList.Create;
  for I := 1 to Keywords do
    Result.Add(Name + ':' + HelpString + IntToStr(I));
end;

function TBasicViewer.CanShowTableOfContents: Boolean;
begin
  Writeln('  ', Name, '.CanShowTableOfContents = ', Contents);
  Result := Contents;
end;

procedure TBasicViewer.ShowTableOfContents; begin Writeln('  ', Name, '.ShowTableOfContents'); end;
procedure TBasicViewer.ShowHelp(const HelpString: string); begin Writeln('  ', Name, '.ShowHelp(', HelpString, ')'); end;
procedure TBasicViewer.NotifyID(const ViewerID: Integer); begin Writeln('  ', Name, '.NotifyID(', ViewerID, ')'); ID := ViewerID; end;
procedure TBasicViewer.SoftShutDown; begin Writeln('  ', Name, '.SoftShutDown'); end;
procedure TBasicViewer.ShutDown; begin Writeln('  ', Name, '.ShutDown'); end;

function TExtViewer.UnderstandsTopic(const Topic: string): Boolean;
begin
  Result := (Self.Topic <> '') and SameText(Topic, Self.Topic);
  Writeln('  ', Name, '.UnderstandsTopic(', Topic, ') = ', Result);
end;

procedure TExtViewer.DisplayTopic(const Topic: string); begin Writeln('  ', Name, '.DisplayTopic(', Topic, ')'); end;

function TExtViewer.UnderstandsContext(const ContextID: THelpContext; const HelpFileName: string): Boolean;
begin
  Result := ContextID = Context;
  Writeln('  ', Name, '.UnderstandsContext(', ContextID, ', ', HelpFileName, ') = ', Result);
end;

procedure TExtViewer.DisplayHelpByContext(const ContextID: THelpContext; const HelpFileName: string);
begin
  Writeln('  ', Name, '.DisplayHelpByContext(', ContextID, ', ', HelpFileName, ')');
end;

procedure TExtViewer.DisplayIndex(const Topic: string); begin Writeln('  ', Name, '.DisplayIndex(', Topic, ')'); end;
procedure TExtViewer.DisplaySearch(const Topic: string); begin Writeln('  ', Name, '.DisplaySearch(', Topic, ')'); end;
procedure TExtViewer.DisplayTopic(const Topic, Anchor: string); begin Writeln('  ', Name, '.DisplayTopic(', Topic, ', ', Anchor, ')'); end;

function TExtViewer.CallWinHelp(Handle: THandle; const HelpFile: string; Command: Word; Data: NativeUInt): Boolean;
begin
  Writeln('  ', Name, '.CallWinHelp(', Handle, ', ', HelpFile, ', ', Command, ', ', Data, ')');
  Result := True;
end;

function TSelector.SelectKeyword(Keywords: TStrings): Integer;
begin
  Writeln('  Selector.SelectKeyword(', Keywords.CommaText, ')');
  Result := Keywords.Count - 1;
end;

function TSelector.TableOfContents(Contents: TStrings): Integer;
begin
  Writeln('  Selector.TableOfContents(', Contents.CommaText, ')');
  Result := Contents.Count - 1;
end;

var
  HS: IHelpSystem;
  HS2: IHelpSystem2;
  HS3: IHelpSystem3;
  A, B: TBasicViewer;
  C, D: TExtViewer;
  IA, IB, IC, ID: ICustomHelpViewer;
  M: IHelpManager;
  AgainID: Integer;

procedure Step(const Title: string; Proc: TProc);
begin
  Writeln(Title);
  try
    Proc;
  except
    on E: Exception do Writeln('  raised ', E.ClassName, ': ', E.Message);
  end;
end;

begin
  Writeln('GetHelpSystem: ', GetHelpSystem(HS), ' ', HS <> nil);
  Writeln('IHelpSystem2: ', GetHelpSystem(HS2), ' IHelpSystem3: ', GetHelpSystem(HS3));
  Step('ShowHelp, no viewer', procedure begin HS.ShowHelp('alpha', 'a.hlp'); end);
  Step('ShowContextHelp, no viewer', procedure begin HS.ShowContextHelp(5, 'a.hlp'); end);
  Step('ShowTopicHelp, no viewer', procedure begin HS.ShowTopicHelp('topic', 'a.hlp'); end);
  Step('ShowTableOfContents, no viewer', procedure begin HS.ShowTableOfContents; end);
  Step('ShowIndex, no viewer', procedure begin HS3.ShowIndex('ix', 'a.hlp'); end);
  Step('Hook HELP_CONTEXT, no viewer', procedure begin Writeln('  = ', HS.Hook(7, 'a.hlp', 1, 5)); end);
  Step('Hook HELP_KEY, no viewer', procedure begin Writeln('  = ', HS.Hook(7, 'a.hlp', 257, 0)); end);
  A := TBasicViewer.Create('A', 0, False); IA := A;
  Writeln('RegisterViewer A: ', RegisterViewer(IA, M), ' manager is the help system: ', (M as IInterface) = (HS as IInterface));
  Writeln('handle=', M.GetHandle, ' file=', M.GetHelpFile);
  Step('ShowHelp, no viewer understands', procedure begin HS.ShowHelp('beta', 'b.hlp'); end);
  Step('ShowContextHelp, basic viewers only', procedure begin HS.ShowContextHelp(5, 'b.hlp'); end);
  Step('ShowTopicHelp, basic viewers only', procedure begin HS.ShowTopicHelp('topic', 'b.hlp'); end);
  Step('ShowTableOfContents, none can', procedure begin HS.ShowTableOfContents; end);
  Step('ShowSearch, no extended viewer', procedure begin HS3.ShowSearch('sr', 'b.hlp'); end);
  B := TBasicViewer.Create('B', 2, True); IB := B;
  Writeln('RegisterViewer B: ', RegisterViewer(IB, M));
  Step('ShowHelp, one viewer of two matches', procedure begin HS.ShowHelp('beta', 'c.hlp'); end);
  Step('ShowTableOfContents, one viewer can', procedure begin HS.ShowTableOfContents; end);
  C := TExtViewer.Create('C', 1, True); C.Context := 5; C.Topic := 'topic'; IC := C;
  Writeln('RegisterViewer C: ', RegisterViewer(IC, M));
  D := TExtViewer.Create('D', 0, False); D.Context := 5; D.Topic := 'topic'; ID := D;
  Writeln('RegisterViewer D: ', RegisterViewer(ID, M));
  Step('ShowHelp, two viewers understand', procedure begin HS.ShowHelp('alpha', 'd.hlp'); end);
  Writeln('file=', M.GetHelpFile);
  Step('ShowContextHelp 5, two understand', procedure begin HS.ShowContextHelp(5, 'e.hlp'); end);
  Step('ShowContextHelp 6, none understands', procedure begin HS.ShowContextHelp(6, 'e.hlp'); end);
  Step('ShowTopicHelp topic, two understand', procedure begin HS.ShowTopicHelp('topic', 'f.hlp'); end);
  Step('ShowTopicHelp other, none understands', procedure begin HS.ShowTopicHelp('other', 'f.hlp'); end);
  Step('ShowTopicHelp with an anchor', procedure begin HS3.ShowTopicHelp('topic', 'anc', 'f.hlp'); end);
  Step('ShowTableOfContents, two can, no selector', procedure begin HS.ShowTableOfContents; end);
  Step('ShowIndex, two viewers, no selector', procedure begin HS3.ShowIndex('ix', 'g.hlp'); end);
  Step('ShowSearch, two viewers, no selector', procedure begin HS3.ShowSearch('sr', 'g.hlp'); end);
  Step('Hook HELP_CONTEXT 5', procedure begin Writeln('  = ', HS.Hook(7, 'h.hlp', 1, 5)); end);
  Step('Hook HELP_CONTEXTPOPUP 5', procedure begin Writeln('  = ', HS.Hook(7, 'h.hlp', 8, 5)); end);
  Step('Hook HELP_CONTENTS', procedure begin Writeln('  = ', HS.Hook(7, 'h.hlp', 3, 0)); end);
  Step('Hook HELP_QUIT', procedure begin Writeln('  = ', HS.Hook(7, 'h.hlp', 2, 0)); end);
  Step('Hook HELP_KEY', procedure begin Writeln('  = ', HS.Hook(7, 'h.hlp', 257, 0)); end);
  Step('Hook HELP_FINDER', procedure begin Writeln('  = ', HS.Hook(7, 'i.hlp', 11, 0)); end);
  Writeln('handle=', M.GetHandle, ' file=', M.GetHelpFile);
  Step('UnderstandsKeyword alpha', procedure begin Writeln('  = ', HS2.UnderstandsKeyword('alpha', 'i.hlp')); end);
  Step('SetFilter', procedure begin HS3.SetFilter('x'); end);
  Step('GetFilter', procedure begin Writeln('  = ', HS3.GetFilter); end);
  HS.AssignHelpSelector(TSelector.Create);
  Step('ShowHelp alpha with a selector', procedure begin HS.ShowHelp('alpha', 'j.hlp'); end);
  Step('ShowTableOfContents with a selector', procedure begin HS.ShowTableOfContents; end);
  Step('ShowIndex with a selector', procedure begin HS3.ShowIndex('ix', 'j.hlp'); end);
  Step('ShowSearch with a selector', procedure begin HS3.ShowSearch('sr', 'j.hlp'); end);
  Step('B released', procedure begin M.Release(B.ID); end);
  Step('ShowHelp alpha, B released', procedure begin HS.ShowHelp('alpha', 'k.hlp'); end);
  Step('Release 99', procedure begin M.Release(99); end);
  Step('A registered again', procedure begin Writeln('  = ', RegisterViewer(IA, M)); end);
  AgainID := A.ID;
  Step('ShowHelp beta', procedure begin HS.ShowHelp('beta', 'l.hlp'); end);
  M.Release(1);
  M.Release(AgainID);
  M.Release(C.ID);
  M.Release(D.ID);
  Step('ShowHelp, every viewer released', procedure begin HS.ShowHelp('alpha', 'm.hlp'); end);
  HS := nil; HS2 := nil; HS3 := nil; M := nil;
  IA := nil; IB := nil; IC := nil; ID := nil;
  Writeln('end');
end.

(* Output:
GetHelpSystem: TRUE TRUE
IHelpSystem2: TRUE IHelpSystem3: TRUE
ShowHelp, no viewer
ShowContextHelp, no viewer
  raised EHelpSystemException: No context-sensitive help installed
ShowTopicHelp, no viewer
  raised EHelpSystemException: No topic-based help system installed
ShowTableOfContents, no viewer
  raised EHelpSystemException: Unable to find a Table of Contents
ShowIndex, no viewer
  raised EHelpSystemException: Unable to open Index
Hook HELP_CONTEXT, no viewer
  =   raised EHelpSystemException: No context-sensitive help installed
Hook HELP_KEY, no viewer
  = TRUE
RegisterViewer A:   A.NotifyID(1)
0 manager is the help system: TRUE
handle=0 file=a.hlp
ShowHelp, no viewer understands
  A.UnderstandsKeyword(beta) = 0
  raised EHelpSystemException: No help found for beta
ShowContextHelp, basic viewers only
  raised EHelpSystemException: No context-sensitive help installed
ShowTopicHelp, basic viewers only
  raised EHelpSystemException: No topic-based help system installed
ShowTableOfContents, none can
  A.CanShowTableOfContents = FALSE
  raised EHelpSystemException: Unable to find a Table of Contents
ShowSearch, no extended viewer
  raised EHelpSystemException: Unable to open Search
RegisterViewer B:   B.NotifyID(2)
0
ShowHelp, one viewer of two matches
  A.UnderstandsKeyword(beta) = 0
  B.UnderstandsKeyword(beta) = 2
  B.ShowHelp(beta)
ShowTableOfContents, one viewer can
  A.CanShowTableOfContents = FALSE
  B.CanShowTableOfContents = TRUE
  B.GetViewerName
  B.ShowTableOfContents
RegisterViewer C:   C.NotifyID(3)
0
RegisterViewer D:   D.NotifyID(4)
0
ShowHelp, two viewers understand
  A.UnderstandsKeyword(alpha) = 0
  B.UnderstandsKeyword(alpha) = 2
  C.UnderstandsKeyword(alpha) = 1
  D.UnderstandsKeyword(alpha) = 0
  B.GetHelpStrings(alpha)
  C.GetHelpStrings(alpha)
  B.ShowHelp(B:alpha1)
file=d.hlp
ShowContextHelp 5, two understand
  C.UnderstandsContext(5, e.hlp) = TRUE
  D.UnderstandsContext(5, e.hlp) = TRUE
  D.DisplayHelpByContext(5, e.hlp)
ShowContextHelp 6, none understands
  C.UnderstandsContext(6, e.hlp) = FALSE
  D.UnderstandsContext(6, e.hlp) = FALSE
  raised EHelpSystemException: No help found for context 6
ShowTopicHelp topic, two understand
  C.UnderstandsTopic(topic) = TRUE
  C.DisplayTopic(topic)
ShowTopicHelp other, none understands
  C.UnderstandsTopic(other) = FALSE
  D.UnderstandsTopic(other) = FALSE
ShowTopicHelp with an anchor
  C.UnderstandsTopic(topic) = TRUE
  C.DisplayTopic(topic, anc)
ShowTableOfContents, two can, no selector
  A.CanShowTableOfContents = FALSE
  B.CanShowTableOfContents = TRUE
  B.GetViewerName
  C.CanShowTableOfContents = TRUE
  C.GetViewerName
  D.CanShowTableOfContents = FALSE
  raised EHelpSystemException: Unable to find a Table of Contents
ShowIndex, two viewers, no selector
  C.GetViewerName
  D.GetViewerName
  raised EHelpSystemException: Unable to open Index
ShowSearch, two viewers, no selector
  C.GetViewerName
  D.GetViewerName
  raised EHelpSystemException: Unable to open Search
Hook HELP_CONTEXT 5
  =   C.UnderstandsContext(5, h.hlp) = TRUE
  D.UnderstandsContext(5, h.hlp) = TRUE
  D.DisplayHelpByContext(5, h.hlp)
TRUE
Hook HELP_CONTEXTPOPUP 5
  =   C.UnderstandsContext(5, h.hlp) = TRUE
  D.UnderstandsContext(5, h.hlp) = TRUE
  D.DisplayHelpByContext(5, h.hlp)
TRUE
Hook HELP_CONTENTS
  =   A.CanShowTableOfContents = FALSE
  B.CanShowTableOfContents = TRUE
  B.GetViewerName
  C.CanShowTableOfContents = TRUE
  C.GetViewerName
  D.CanShowTableOfContents = FALSE
  raised EHelpSystemException: Unable to find a Table of Contents
Hook HELP_QUIT
  =   A.SoftShutDown
  B.SoftShutDown
  C.SoftShutDown
  D.SoftShutDown
TRUE
Hook HELP_KEY
  =   C.CallWinHelp(7, h.hlp, 257, 0)
TRUE
Hook HELP_FINDER
  =   C.CallWinHelp(7, i.hlp, 11, 0)
TRUE
handle=0 file=i.hlp
UnderstandsKeyword alpha
  =   A.UnderstandsKeyword(alpha) = 0
  B.UnderstandsKeyword(alpha) = 2
TRUE
SetFilter
  raised EHelpSystemException: No help viewer that supports filters
GetFilter
  =   raised EHelpSystemException: No help viewer that supports filters
ShowHelp alpha with a selector
  A.UnderstandsKeyword(alpha) = 0
  B.UnderstandsKeyword(alpha) = 2
  C.UnderstandsKeyword(alpha) = 1
  D.UnderstandsKeyword(alpha) = 0
  B.GetHelpStrings(alpha)
  C.GetHelpStrings(alpha)
  Selector.SelectKeyword(B:alpha1,B:alpha2,C:alpha1)
  C.ShowHelp(C:alpha1)
ShowTableOfContents with a selector
  A.CanShowTableOfContents = FALSE
  B.CanShowTableOfContents = TRUE
  B.GetViewerName
  C.CanShowTableOfContents = TRUE
  C.GetViewerName
  D.CanShowTableOfContents = FALSE
  Selector.TableOfContents(BView,CView)
  C.ShowTableOfContents
ShowIndex with a selector
  C.GetViewerName
  D.GetViewerName
  Selector.TableOfContents(CView,DView)
  D.DisplayIndex(ix)
ShowSearch with a selector
  C.GetViewerName
  D.GetViewerName
  Selector.TableOfContents(CView,DView)
  D.DisplaySearch(sr)
B released
ShowHelp alpha, B released
  A.UnderstandsKeyword(alpha) = 0
  C.UnderstandsKeyword(alpha) = 1
  D.UnderstandsKeyword(alpha) = 0
  C.ShowHelp(alpha)
Release 99
A registered again
  =   A.NotifyID(5)
0
ShowHelp beta
  A.UnderstandsKeyword(beta) = 0
  C.UnderstandsKeyword(beta) = 1
  D.UnderstandsKeyword(beta) = 0
  A.UnderstandsKeyword(beta) = 0
  C.ShowHelp(beta)
ShowHelp, every viewer released
end
*)
