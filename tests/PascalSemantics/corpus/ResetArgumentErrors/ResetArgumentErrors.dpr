program ResetArgumentErrors;
{ Reset's and Rewrite's arguments after the file, and FilePos's and FileSize's type, as dcc64 37.0 checks them (TO-DO-PAS
  "Native Pascal: FilePos's and FileSize's Type and Reset's Extra Arguments, as dcc64"): a file's name of a string, a
  character, a PChar or a Variant given to a file of any kind; an untyped file's record size, an integer, and after it
  an integer, which it does not read; E2008 for another value in either place; a file of another kind given an integer
  or a third argument E2034; a fourth argument "')' expected" at its comma, the rest of the block not read; FilePos and
  FileSize named 'Integer'. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TE = (eA, eB);

var
  F: file;
  FI: file of Integer;
  T: Text;
  S: string;
  I: Integer;
  I64: Int64;
  D: Double;
  C: Char;
  W: WideChar;
  P: Pointer;
  PC: PChar;
  V: Variant;
  E: TE;
  SS: ShortString;
  AS1: AnsiString;

procedure T01; begin Reset(F, 1, 2); Rewrite(F, 1, 2); Reset(F, I, I); Reset(F, 1, I64); end;
procedure T02; begin Reset(F, 'a'); Reset(F, 'a', 2); Reset(F, S, 2); Reset(F, C, 2); Rewrite(F, 'a', 2); end;
procedure T03; begin Reset(F, PC); Reset(F, V); Reset(F, W); Reset(F, SS); Reset(F, AS1); Reset(F, 'abc', I64); end;
procedure T04; begin Reset(F, 1, 'a'          );          end;
procedure T05; begin Reset(F, 1, D          );          end;
procedure T06; begin Reset(F, 1, S          );          end;
procedure T07; begin Reset(F, 1, P          );          end;
procedure T08; begin Rewrite(F, 1, 'a'          );          end;
procedure T09; begin Reset(F, 1, 2.5          );          end;
procedure T10; begin Reset(F, 1, True          );          end;
procedure T11; begin Reset(F, 1, C          );          end;
procedure T12; begin Reset(F, 1, nil          );          end;
procedure T13; begin Reset(F, 1, V          );          end;
procedure T14; begin Reset(F, 'a', 'b'          );          end;
procedure T15; begin Reset(F, 'a', S          );          end;
procedure T16; begin Reset(F, D, 2          );          end;
procedure T17; begin Reset(F, nil, 2          );          end;
procedure T18; begin Reset(F, True, 2          );          end;
procedure T19; begin Reset(F, 1.5          );          end;
procedure T20; begin Reset(F, E          );          end;
procedure T21; begin Reset(FI, 1          );          end;
procedure T22; begin Reset(FI, 1, 2          );          end;
procedure T23; begin Reset(T, 1          );          end;
procedure T24; begin Reset(T, 1, 2          );          end;
procedure T25; begin Rewrite(FI, 1, 2          );          end;
procedure T26; begin Rewrite(T, 1, 2          );          end;
procedure T27; begin Reset(T, 'a', 1          );          end;
procedure T28; begin Reset(FI, 'a', 1          );          end;
procedure T29; begin Reset(T, S, I          );          end;
procedure T30; begin Reset(T, 1.5          );          end;
procedure T31; begin Reset(T, nil          );          end;
procedure T32; begin Reset(T, 'a'); Rewrite(T, 'a'); Reset(FI, 'a'); Rewrite(FI, S); end;
procedure T33; begin Reset(F, 1, Foo          );          end;
procedure T34; begin Reset(F, 1, 2, 3); I := 'x'; end;
procedure T35; begin I := 'y'; end;
procedure T36; begin Reset(F, 'a', 2, 3); I := 'x'; end;
procedure T37; begin I := 'z'; end;
procedure T38; begin E := FilePos(F); end;
procedure T39; begin E := FileSize(FI); end;
procedure T40; begin S := FilePos(FI); end;
procedure T41; begin E := FileSize(T); end;
procedure T42; begin E := FilePos(F) + 1; end;
procedure T43; begin E := Abs(FileSize(F)); end;
procedure T44; begin E := FileSize(F) + I64; end;
procedure T45; begin E := FilePos(Foo[1]          );          end;
procedure T46; begin E := FileSize(Foo[1]          );          end;

begin
end.
