program DelphiMessages;
{ The run-time library's messages in Delphi 13's words (TO-DO-PAS "Native Pascal: Messages That Differ From Delphi's"): a
  list's index outside its range names the list's class and its range, or that it is empty (TList, TObjectList,
  TStringList, an insertion's range up to the count); a thread started twice, and the current thread, which the program did
  not create, waited for and terminated; a task that raises and one cancelled; a conversion of an unknown type and an
  unknown family; a zip file's missing file, EZipFileNotFoundException with its name. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, System.Contnrs, System.ConvUtils, System.StdConvs, System.IOUtils, System.Threading,
  System.Zip;

procedure Show(const What: string; E: Exception);
begin
  Writeln(What, ': ', E.ClassName, ': ', E.Message);
end;

type
  TIdle = class(TThread)
  protected
    procedure Execute; override;
  end;

procedure TIdle.Execute;
begin
  while not Terminated do
    Sleep(5);
end;

var
  L: TList;
  S: TStringList;
  O: TObjectList;
  C: TComponent;
  T: TIdle;
  Z: TZipFile;
  Bytes: TBytes;
  ZipName: string;
  Task: ITask;
begin
  L := TList.Create;
  try L[0] := nil; except on E: Exception do Show('TList empty put', E); end;
  L.Add(nil);
  try Writeln(L[1] = nil); except on E: Exception do Show('TList get', E); end;
  try L.Delete(3); except on E: Exception do Show('TList delete', E); end;
  try L.Exchange(0, 2); except on E: Exception do Show('TList exchange', E); end;
  try L.Insert(5, nil); except on E: Exception do Show('TList insert', E); end;
  try L.Move(0, 4); except on E: Exception do Show('TList move', E); end;
  L.Free;
  S := TStringList.Create;
  try Writeln(S[0]); except on E: Exception do Show('TStringList empty get', E); end;
  S.Add('a');
  S.Add('b');
  try Writeln(S[2]); except on E: Exception do Show('TStringList get', E); end;
  try S[-1] := 'x'; except on E: Exception do Show('TStringList put', E); end;
  try S.Delete(9); except on E: Exception do Show('TStringList delete', E); end;
  try S.Insert(4, 'x'); except on E: Exception do Show('TStringList insert', E); end;
  try S.Exchange(0, 7); except on E: Exception do Show('TStringList exchange', E); end;
  try Writeln(S.Objects[3] = nil); except on E: Exception do Show('TStringList objects', E); end;
  try S.Objects[5] := nil; except on E: Exception do Show('TStringList put object', E); end;
  S.Free;
  O := TObjectList.Create;
  try Writeln(O[1] = nil); except on E: Exception do Show('TObjectList get', E); end;
  O.Free;
  C := TComponent.Create(nil);
  try Writeln(C.Components[0] = nil); except on E: Exception do Show('Components of none', E); end;
  C.Free;
  T := TIdle.Create(False);
  try T.Start; except on E: Exception do Show('Start running', E); end;
  T.Terminate;
  T.WaitFor;
  T.Free;
  try TThread.CurrentThread.WaitFor; except on E: Exception do Show('WaitFor external', E); end;
  try TThread.CurrentThread.Terminate; except on E: Exception do Show('Terminate external', E); end;
  Task := TTask.Run(procedure begin raise Exception.Create('inner'); end);
  try Task.Wait; except on E: Exception do Show('Task raises', E); end;
  Task := TTask.Create(procedure begin Sleep(50); end);
  Task.Cancel;
  try Task.Wait; except on E: Exception do Show('Task cancelled', E); end;
  try Convert(1, TConvType(9999), duMeters); except on E: Exception do Show('Convert unknown type', E); end;
  try Writeln(ConvFamilyToDescription(TConvFamily(9999))); except on E: Exception do Show('Family unknown', E); end;
  ZipName := TPath.Combine(TPath.GetTempPath, 'npas-messages-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName) + '.zip');
  Z := TZipFile.Create;
  try
    Z.Open(ZipName, zmWrite);
    Z.Add(TEncoding.UTF8.GetBytes('hello'), 'a.txt');
    Z.Close;
    Z.Open(ZipName, zmRead);
    try
      Z.Read('missing.txt', Bytes);
    except
      on E: EZipFileNotFoundException do Writeln('Zip missing: ', E.ClassName, ': ', E.Message, ' [', E.FileName, ']');
    end;
    Z.Close;
  finally
    Z.Free;
    TFile.Delete(ZipName);
  end;
end.

(* Output:
TList empty put: EListError: List index out of bounds (0).  TList is empty
TList get: EListError: List index out of bounds (1).  TList range is 0..0
TList delete: EListError: List index out of bounds (3).  TList range is 0..0
TList exchange: EListError: List index out of bounds (2).  TList range is 0..0
TList insert: EListError: List index out of bounds (5).  TList range is 0..1
TList move: EListError: List index out of bounds (4).  TList range is 0..0
TStringList empty get: EStringListError: List index out of bounds (0).  TStringList is empty
TStringList get: EStringListError: List index out of bounds (2).  TStringList range is 0..1
TStringList put: EStringListError: List index out of bounds (-1).  TStringList range is 0..1
TStringList delete: EStringListError: List index out of bounds (9).  TStringList range is 0..1
TStringList insert: EStringListError: List index out of bounds (4).  TStringList range is 0..2
TStringList exchange: EStringListError: List index out of bounds (7).  TStringList range is 0..1
TStringList objects: EStringListError: List index out of bounds (3).  TStringList range is 0..1
TStringList put object: EStringListError: List index out of bounds (5).  TStringList range is 0..1
TObjectList get: EListError: List index out of bounds (1).  TObjectList is empty
Components of none: EListError: List index out of bounds (0).  TComponent is empty
Start running: EThread: Cannot call Start on a running or suspended thread
WaitFor external: EThread: Cannot wait for an externally created thread
Terminate external: EThread: Cannot terminate an externally created thread
Task raises: EAggregateException: One or more errors occurred
Task cancelled: EOperationCancelled: Operation Cancelled
Convert unknown type: EConversionError: Incompatible conversion types [[$0000270F], Meters]
[$0000270F]
Zip missing: EZipFileNotFoundException: The specified file was not found [missing.txt]
*)
