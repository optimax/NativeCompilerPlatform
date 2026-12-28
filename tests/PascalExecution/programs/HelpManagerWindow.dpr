program HelpManagerWindow;
{ System.HelpIntfs' IHelpManager.GetHandle in a program with a window, 0 as dcc64 37.0's gives it (TO-DO-PAS "Native
  Pascal: The Help Manager's Handle in a Program With Windows"): before the window, with it, after Hook's requests
  with its handle and after it is gone. dcc64's probes showed 0 with the window shown and active too, and in a VCL
  program with its main form shown; the test's window stays hidden. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, System.SysUtils, System.Classes, System.HelpIntfs;

type
  TViewer = class(TInterfacedObject, ICustomHelpViewer)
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

function TViewer.GetViewerName: string;
begin
  Result := 'window';
end;

function TViewer.UnderstandsKeyword(const HelpString: string): Integer;
begin
  Result := 0;
end;

function TViewer.GetHelpStrings(const HelpString: string): TStringList;
begin
  Result := nil;
end;

function TViewer.CanShowTableOfContents: Boolean;
begin
  Result := False;
end;

procedure TViewer.ShowTableOfContents;
begin
end;

procedure TViewer.ShowHelp(const HelpString: string);
begin
end;

procedure TViewer.NotifyID(const ViewerID: Integer);
begin
end;

procedure TViewer.SoftShutDown;
begin
end;

procedure TViewer.ShutDown;
begin
end;

procedure Request(const HS: IHelpSystem; Wnd: HWND; Command: Word; Data: NativeInt);
var
  Done: Boolean;
begin
  try
    Done := HS.Hook(Wnd, 'window.hlp', Command, Data);
    WriteLn('Hook ', Command, ': ', Done);
  except
    on E: EHelpSystemException do
      WriteLn('Hook ', Command, ': ', E.ClassName, ' ', E.Message);
  end;
end;

var
  Viewer: ICustomHelpViewer;
  Manager: IHelpManager;
  HS: IHelpSystem;
  Wnd: HWND;
  ID: Integer;
begin
  Viewer := TViewer.Create;
  ID := RegisterViewer(Viewer, Manager);
  WriteLn('no window: ', Manager.GetHandle);
  Wnd := CreateWindowEx(0, 'STATIC', 'help', WS_OVERLAPPEDWINDOW, 0, 0, 200, 100, 0, 0, HInstance, nil);
  WriteLn('window: ', Wnd <> 0, ' ', Manager.GetHandle, ' ', Manager.GetHandle = Wnd);
  GetHelpSystem(HS);
  Request(HS, Wnd, HELP_CONTENTS, 0);
  Request(HS, Wnd, HELP_CONTEXT, 5);
  Request(HS, Wnd, HELP_QUIT, 0);
  WriteLn('after Hook: ', Manager.GetHandle, ' ', Manager.GetHelpFile);
  DestroyWindow(Wnd);
  WriteLn('window gone: ', Manager.GetHandle, ' ', IsWindow(Wnd));
  HS := nil;
  Manager.Release(ID);
  Manager := nil;
  Viewer := nil;
end.

(* Output:
no window: 0
window: TRUE 0 FALSE
Hook 3: EHelpSystemException Unable to find a Table of Contents
Hook 1: EHelpSystemException No context-sensitive help installed
Hook 2: TRUE
after Hook: 0 window.hlp
window gone: 0 FALSE
*)
