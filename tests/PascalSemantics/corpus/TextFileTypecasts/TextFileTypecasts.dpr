program TextFileTypecasts;
{ Typecasts between file types, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2089 for a Typecast Between Text and
  Another File Type"): between Text and another file type, an untyped or a typed one, either way, of a variable, a var or a
  const parameter, E2089; between an untyped file and a typed one, two typed files, and Text and TextFile, taken (a file
  assigned through one E2015). }
{$APPTYPE CONSOLE}
type
  TIntFile = file of Integer;
  TByteFile = file of Byte;
var
  T: Text;
  F: file;
  G: TIntFile;
  H: TByteFile;
  T2: TextFile;

procedure Vars;
begin
  file(T) := F;
  Text(F) := T;
  Text(G) := T;
  TIntFile(T) := G;
  TIntFile(F) := G;
  file(G) := F;
  TByteFile(G) := H;
  Text(T2) := T;
  TextFile(T) := T2;
end;

procedure Params(var A: Text; var B: file; var C: TIntFile; const D: Text; const E: file; const K: TIntFile);
begin
  Reset(file(A));
  Reset(Text(B));
  Reset(Text(C));
  Reset(TIntFile(A));
  Reset(file(D));
  Reset(Text(E));
  Reset(Text(K));
  Reset(TIntFile(D));
end;

begin
  Reset(file(T));
  Reset(Text(F));
  Reset(Text(G));
  Reset(TIntFile(T));
  Reset(file(G));
  Reset(TIntFile(F));
  Reset(TByteFile(G));
  WriteLn(file(T));
  WriteLn(Text(F));
end.
