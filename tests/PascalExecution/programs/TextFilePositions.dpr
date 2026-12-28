program TextFilePositions;
{ FilePos and FileSize of a text file, as dcc64 37.0 gives them (TO-DO-PAS "Native Pascal: FilePos and FileSize of a
  Text File, as dcc64"; the Language Reference's section 16, item 30, removed): in records of the file's buffer's size,
  128 bytes, or the size SetTextBuf gives it, the position the one Windows keeps, after the bytes the buffer has written
  or read, not those it holds; for a file opened by Rewrite, Reset or Append, of a var and of a const parameter; -1 and
  the I/O error 103 for one assigned or closed, and for Input and ErrOutput, which are opened at their first use, under
  $I-, EInOutError under $I+. Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

var
  T: Text;
  Name: string;
  K: Integer;
  S: string;
  C: Char;
  Buf: array[0..999] of Byte;
  Small: array[0..49] of Byte;

procedure Show(const What: string);
var
  P, Z: Int64;
  E1, E2: Integer;
begin
  {$I-}
  P := FilePos(T);
  E1 := IOResult;
  Z := FileSize(T);
  E2 := IOResult;
  {$I+}
  Writeln(What, ': pos ', P, ' (', E1, ') size ', Z, ' (', E2, ')');
end;

procedure ShowConst(const F: Text);
begin
  Writeln('const: pos ', FilePos(F), ' size ', FileSize(F));
end;

procedure ShowVar(var F: Text);
begin
  Writeln('var: pos ', FilePos(F), ' size ', FileSize(F));
end;

begin
  Name := ParamStr(0) + '.txt';
  Assign(T, Name);
  Show('assigned');
  Rewrite(T);
  Show('rewritten');
  for K := 1 to 20 do Write(T, 'abcdefghij');
  Show('200 written');
  for K := 1 to 10 do Write(T, 'abcdefghij');
  Show('300 written');
  Flush(T);
  Show('flushed');
  for K := 1 to 2000 do Write(T, 'abcdefghij');
  Show('20300 written');
  ShowConst(T);
  ShowVar(T);
  Writeln(T);
  Show('line');
  Close(T);
  Show('closed');
  Reset(T);
  Show('reset');
  Read(T, C);
  Show('one char read');
  for K := 1 to 199 do Read(T, C);
  Show('200 read');
  Readln(T, S);
  Show('line read');
  Close(T);
  Append(T);
  Show('append');
  Write(T, 'xyz');
  Show('append 3');
  Close(T);
  Reset(T);
  Show('reset again');
  Readln(T);
  Readln(T, S);
  Show('two lines');
  Writeln('[', S, ']');
  Close(T);

  Writeln('SetTextBuf');
  SetTextBuf(T, Buf);
  Rewrite(T);
  for K := 1 to 250 do Write(T, 'abcdefghij');
  Show('2500 written, 1000 buffer');
  Close(T);
  Reset(T);
  Read(T, C);
  Show('one read');
  SetTextBuf(T, Small);
  Show('small buffer');
  Read(T, C);
  Show('two read');
  for K := 1 to 1200 do Read(T, C);
  Show('1202 read');
  Close(T);
  Assign(T, Name);
  Rewrite(T);
  for K := 1 to 250 do Write(T, 'abcdefghij');
  Show('2500 written, own buffer');
  SetTextBuf(T, Small, 7);
  Show('7 bytes');
  Write(T, 'abcdefghijklmnopqrstuvwxyz');
  Show('26 more');
  Close(T);
  Erase(T);

  Writeln('Standard');
  {$I-}
  Writeln(FilePos(Input), ' ', IOResult);
  Writeln(FileSize(Input), ' ', IOResult);
  Writeln(FilePos(ErrOutput), ' ', IOResult);
  {$I+}
  try
    K := FilePos(T);
    Writeln(K);
  except
    on E: EInOutError do
      Writeln(E.ClassName, ': ', E.Message, ' ', E.ErrorCode);
  end;
  try
    K := FileSize(T);
    Writeln(K);
  except
    on E: EInOutError do
      Writeln(E.ClassName, ': ', E.Message, ' ', E.ErrorCode);
  end;
end.
(* Output:
assigned: pos -1 (103) size -1 (103)
rewritten: pos 0 (0) size 0 (0)
200 written: pos 1 (0) size 1 (0)
300 written: pos 2 (0) size 2 (0)
flushed: pos 2 (0) size 2 (0)
20300 written: pos 158 (0) size 158 (0)
const: pos 158 size 158
var: pos 158 size 158
line: pos 158 (0) size 158 (0)
closed: pos -1 (103) size -1 (103)
reset: pos 0 (0) size 158 (0)
one char read: pos 1 (0) size 158 (0)
200 read: pos 2 (0) size 158 (0)
line read: pos 158 (0) size 158 (0)
append: pos 158 (0) size 158 (0)
append 3: pos 158 (0) size 158 (0)
reset again: pos 0 (0) size 158 (0)
two lines: pos 158 (0) size 158 (0)
[xyz]
SetTextBuf
2500 written, 1000 buffer: pos 2 (0) size 2 (0)
one read: pos 1 (0) size 2 (0)
small buffer: pos 20 (0) size 50 (0)
two read: pos 21 (0) size 50 (0)
1202 read: pos 45 (0) size 50 (0)
2500 written, own buffer: pos 19 (0) size 19 (0)
7 bytes: pos 347 (0) size 347 (0)
26 more: pos 350 (0) size 350 (0)
Standard
-1 103
-1 103
-1 103
EInOutError: I/O error 103 103
EInOutError: I/O error 103 103
*)
