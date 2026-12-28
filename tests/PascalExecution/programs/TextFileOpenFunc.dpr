program TextFileOpenFunc;
{ A text file's OpenFunc and CloseFunc called by the program, as dcc64 37.0's System's (TO-DO-PAS "Native Pascal: finally
  Parts Run Before a Crash Without SysUtils, and the Standard Files' InOutFunc and FlushFunc, as dcc64"): OpenFunc opens
  the file for its Mode, fmInOut for writing at its end (Mode fmOutput after it), and gives an open's error, InOutRes
  left; CloseFunc closes it, what its buffer holds not written; the file's functions are set as it is opened, an open
  that fails leaving them, and AssignFile clears all but OpenFunc. }

{$APPTYPE CONSOLE}

type
  TFunc = function(var F: TTextRec): Integer;

var
  F, G: Text;
  S: string;
  R: Integer;

procedure Show(const What: string; R: Integer; var T: Text);
var
  Rec: TTextRec absolute T;
begin
  WriteLn(What, ' ', R, ': Mode ', Rec.Mode - fmClosed, ' Open ', Assigned(Rec.OpenFunc), ' InOut ', Assigned(Rec.InOutFunc),
    ' Flush ', Assigned(Rec.FlushFunc), ' Close ', Assigned(Rec.CloseFunc));
end;

function Call(Func: Pointer; var T: Text): Integer;
begin
  Result := TFunc(Func)(TTextRec(T));
end;

begin
  AssignFile(F, ParamStr(0) + '.txt');
  TTextRec(F).Mode := fmOutput;
  R := Call(TTextRec(F).OpenFunc, F);
  Show('opened for output', R, F);
  Write(F, 'abc');
  R := Call(TTextRec(F).CloseFunc, F);
  Show('CloseFunc', R, F);
  WriteLn('BufPos ', TTextRec(F).BufPos);
  TTextRec(F).Mode := fmInput;
  R := Call(TTextRec(F).OpenFunc, F);
  Show('opened for input', R, F);
  ReadLn(F, S);
  WriteLn('read ''', S, '''');
  CloseFile(F);
  Show('closed', 0, F);
  TTextRec(F).Mode := fmInOut;
  R := Call(TTextRec(F).OpenFunc, F);
  Show('opened for appending', R, F);
  Write(F, 'def');
  CloseFile(F);
  Reset(F);
  ReadLn(F, S);
  WriteLn('read ''', S, '''');
  CloseFile(F);
  AssignFile(F, ParamStr(0) + '.txt');
  Show('assigned again', 0, F);
  Erase(F);
  AssignFile(G, ParamStr(0) + '.missing.txt');
  TTextRec(G).Mode := fmInput;
  R := Call(TTextRec(G).OpenFunc, G);
  Show('missing', R, G);
  WriteLn('IOResult ', IOResult);
  AssignFile(G, ParamStr(0) + '.missing.txt');
  {$I-}
  Reset(G);
  {$I+}
  WriteLn('IOResult ', IOResult);
  Show('missing reset', 0, G);
end.
(* Output:
opened for output 0: Mode 2 Open TRUE InOut TRUE Flush TRUE Close TRUE
CloseFunc 0: Mode 0 Open TRUE InOut TRUE Flush TRUE Close TRUE
BufPos 3
opened for input 0: Mode 1 Open TRUE InOut TRUE Flush TRUE Close TRUE
read ''
closed 0: Mode 0 Open TRUE InOut TRUE Flush TRUE Close TRUE
opened for appending 0: Mode 2 Open TRUE InOut TRUE Flush TRUE Close TRUE
read 'def'
assigned again 0: Mode 0 Open TRUE InOut FALSE Flush FALSE Close FALSE
missing 2: Mode 0 Open TRUE InOut TRUE Flush TRUE Close TRUE
IOResult 0
IOResult 2
missing reset 0: Mode 0 Open TRUE InOut TRUE Flush TRUE Close TRUE
*)
