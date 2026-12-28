program IOErrors;
{ I/O errors where the program uses SysUtils (TO-DO-PAS "Native Pascal: Text Files, Read and ReadLn"), as Delphi's:
  under $I+ a file's routine that fails raises EInOutError, its ErrorCode the code and its message Delphi's; Eof of a
  file not open raises it too (104, as dcc64 37.0's); under $I- the code waits in IOResult, and a console WriteLn under
  $I+ raises it after its text (TO-DO-PAS "Native Pascal: I/O Routines While InOutRes Is Set, and a Pending I/O Error
  at a Console Write, as dcc64's"). }
uses
  SysUtils;

var
  F: TextFile;
  I: Integer;
  Name: string;

procedure Report(E: Exception);
begin
  WriteLn(E.ClassName, ' ', EInOutError(E).ErrorCode, ': ', E.Message);
end;

begin
  Name := ParamStr(0) + '.txt';
  AssignFile(F, ParamStr(0) + '.missing');
  try
    Reset(F);
    WriteLn('not here');
  except
    on E: EInOutError do Report(E);
  end;
  AssignFile(F, Name);
  Rewrite(F);
  WriteLn(F, 'abc');
  CloseFile(F);
  Reset(F);
  try
    Read(F, I);
  except
    on E: EInOutError do Report(E);
  end;
  try
    WriteLn(F, 'read only');
  except
    on E: EInOutError do Report(E);
  end;
  CloseFile(F);
  try
    WriteLn(Eof(F));
  except
    on E: EInOutError do Report(E);
  end;
  try
    CloseFile(F);
  except
    on E: Exception do Report(E);
  end;
  Erase(F);
  {$I-}
  Erase(F);
  Reset(F);
  WriteLn('Erased again: ', IOResult, ', then ', IOResult);
  {$I+}
  try
    AssignFile(F, ParamStr(0) + '\no\such\folder.txt');
    Rewrite(F);
  except
    on E: EInOutError do Report(E);
  end;
  {$I-}
  Reset(F);
  {$I+}
  try
    WriteLn('a console WriteLn while an error is pending');
  except
    on E: EInOutError do Report(E);
  end;
end.

(* Output:
EInOutError 2: File not found
EInOutError 106: Invalid numeric input
EInOutError 105: I/O error 105
EInOutError 104: I/O error 104
EInOutError 103: I/O error 103
Erased again: 2, then 0
EInOutError 3: Invalid filename
a console WriteLn while an error is pending
EInOutError 3: Invalid filename
*)
