unit System.Win.ComObj;

{ Delphi's System.Win.ComObj (TO-DO-PAS "Native Pascal: COM's Remaining Parts"): COM's exceptions and the routines that
  raise them, so that a program whose uses clause names ComObj or System.Win.ComObj compiles unchanged. EOleError,
  EOleSysError with its HRESULT, EOleException with its source and help file; OleCheck and OleError, which raise
  EOleSysError for a failure, its message Windows' for the HRESULT; CreateComObject, ProgIDToClassID and
  ClassIDToProgID; and SafeCallErrorProc, which the unit's initialization sets to raise EOleException for a safecall
  method's failure, as Delphi's does, with the description the object left for the thread (IErrorInfo; TO-DO-PAS
  "Native Pascal: COM's Out IUnknowns and the Rest of Winapi.ActiveX"). Written for Native Pascal: nothing in it is
  copied from Delphi's run-time library. }

interface

uses
  Winapi.Windows, Winapi.ActiveX, System.SysUtils;

type
  EOleError = class(Exception);

  { A COM failure: its HRESULT, and Windows' message for it where the message is empty. }
  EOleSysError = class(EOleError)
  private
    FErrorCode: HRESULT;
  public
    constructor Create(const Message: string; ErrorCode: HRESULT; HelpContext: Integer);
    property ErrorCode: HRESULT read FErrorCode write FErrorCode;
  end;

  { A COM object's failure as it describes it: its source and its help file. }
  EOleException = class(EOleSysError)
  private
    FSource: string;
    FHelpFile: string;
  public
    constructor Create(const Message: string; ErrorCode: HRESULT; const Source, HelpFile: string; HelpContext: Integer);
    property Source: string read FSource write FSource;
    property HelpFile: string read FHelpFile write FHelpFile;
  end;

{ A failure (a negative HRESULT) raised as EOleSysError; a success does nothing. }
procedure OleCheck(Result: HRESULT);
procedure OleError(ErrorCode: HRESULT);
{ A class's object made in this process or another (CoCreateInstance), its IUnknown; a failure raised as EOleSysError,
  the class's ID after Windows' message. }
function CreateComObject(const ClassID: TGUID): IUnknown;
{ A program ID's class ID ('Shell.Application'), and a class ID's program ID; a failure raised as EOleSysError. }
function ProgIDToClassID(const ProgID: string): TGUID;
function ClassIDToProgID(const ClassID: TGUID): string;

implementation

constructor EOleSysError.Create(const Message: string; ErrorCode: HRESULT; HelpContext: Integer);
var
  Text: string;
begin
  Text := Message;
  if Text = '' then
    Text := SysErrorMessage(Cardinal(ErrorCode));
  if Text = '' then
    Text := 'OLE error ' + IntToHex(ErrorCode, 8);
  inherited CreateHelp(Text, HelpContext);
  FErrorCode := ErrorCode;
end;

constructor EOleException.Create(const Message: string; ErrorCode: HRESULT; const Source, HelpFile: string; HelpContext: Integer);
begin
  inherited Create(Message, ErrorCode, HelpContext);
  FSource := Source;
  FHelpFile := HelpFile;
end;

procedure OleError(ErrorCode: HRESULT);
begin
  raise EOleSysError.Create('', ErrorCode, 0);
end;

procedure OleCheck(Result: HRESULT);
begin
  if Result < 0 then
    OleError(Result);
end;

{ A failure's EOleSysError names the class after Windows' message, as Delphi 13's does: 'Class not registered, ClassID: '
  and the class's GUID. }
function CreateComObject(const ClassID: TGUID): IUnknown;
var
  Unknown: _IComUnknown;
  Code: HRESULT;
begin
  Code := CoCreateInstance(ClassID, nil, CLSCTX_INPROC_SERVER or CLSCTX_LOCAL_SERVER, IUnknown, Unknown);
  if Code < 0 then
    raise EOleSysError.Create(SysErrorMessage(Cardinal(Code)) + ', ClassID: ' + GUIDToString(ClassID), Code, 0);
  Result := Unknown;
end;

function ProgIDToClassID(const ProgID: string): TGUID;
begin
  OleCheck(CLSIDFromProgID(PWideChar(ProgID), Result));
end;

function ClassIDToProgID(const ClassID: TGUID): string;
var
  ProgID: POleStr;
begin
  OleCheck(ProgIDFromCLSID(ClassID, ProgID));
  Result := ProgID;
  CoTaskMemFree(ProgID);
end;

{ A safecall method's failure (System's SafeCallErrorProc): EOleException, with the object's description, source, help
  file and help context where it left one for the thread (GetErrorInfo), else Windows' message for the HRESULT. }
procedure SafeCallError(ErrorCode: HRESULT; ErrorAddr: Pointer);
var
  ErrorInfo: IErrorInfo;
  Source, Description, HelpFile: WideString;
  HelpContext: Longint;
begin
  HelpContext := 0;
  if (GetErrorInfo(0, ErrorInfo) = S_OK) and (ErrorInfo <> nil) then
  begin
    ErrorInfo.GetSource(Source);
    ErrorInfo.GetDescription(Description);
    ErrorInfo.GetHelpFile(HelpFile);
    ErrorInfo.GetHelpContext(HelpContext);
  end;
  raise EOleException.Create(Description, ErrorCode, Source, HelpFile, HelpContext);
end;

initialization
  SafeCallErrorProc := SafeCallError;

end.
