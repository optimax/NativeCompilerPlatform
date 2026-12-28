program OpenArrayIndexChecks;
(* An open array parameter's index checked under {$R+} as dcc64 37.0 checks it (TO-DO-PAS "Native Pascal: An Open
  Array's Index Checked Under {$R+}, as dcc64"): an index above High or below 0 raises ERangeError, an Int64's beyond 32
  bits too, read, written, given to Inc, of a const, var or value parameter, of integers, strings, characters and an
  array of const, of a static array's, a list's and a dynamic array's elements, a constant index where it is reached;
  under {$R-} the element after the last is read unchecked, the field after a record's array. Written for these
  checks. *)
{$APPTYPE CONSOLE}
uses SysUtils;
type
  TPair = record
    A: array[0..2] of Integer;
    After: Integer;
  end;
var
  R: TPair;
  D: array of Integer;
  Big: Int64;
{$R+}
procedure Read(const A: array of Integer; I: Integer);
begin
  try
    Writeln('read A[', I, '] = ', A[I]);
  except
    on E: Exception do Writeln('read A[', I, ']: ', E.ClassName, ' ', E.Message);
  end;
end;

procedure ReadBig(const A: array of Integer; I: Int64);
begin
  try
    Writeln('read big A[', I, '] = ', A[I]);
  except
    on E: Exception do Writeln('read big A[', I, ']: ', E.ClassName, ' ', E.Message);
  end;
end;

procedure Write(var A: array of Integer; I: Integer);
begin
  try
    A[I] := 77;
    System.Writeln('wrote A[', I, ']');
  except
    on E: Exception do System.Writeln('write A[', I, ']: ', E.ClassName, ' ', E.Message);
  end;
end;

procedure Value(A: array of Integer; I: Integer);
begin
  try
    Inc(A[I]);
    System.Writeln('value A[', I, '] = ', A[I]);
  except
    on E: Exception do System.Writeln('value A[', I, ']: ', E.ClassName, ' ', E.Message);
  end;
end;

procedure Strings(const A: array of string; I: Integer);
begin
  try
    System.Writeln('string A[', I, '] = ', A[I]);
  except
    on E: Exception do System.Writeln('string A[', I, ']: ', E.ClassName, ' ', E.Message);
  end;
end;

procedure Consts(const A: array of const; I: Integer);
begin
  try
    System.Writeln('const A[', I, '].VType = ', A[I].VType);
  except
    on E: Exception do System.Writeln('const A[', I, ']: ', E.ClassName, ' ', E.Message);
  end;
end;

procedure Constant(const A: array of Integer);
begin
  try
    System.Writeln('constant A[2] = ', A[2]);
  except
    on E: Exception do System.Writeln('constant A[2]: ', E.ClassName, ' ', E.Message);
  end;
end;

procedure Chars(const A: array of Char; I: Integer);
begin
  try
    System.Writeln('char A[', I, '] = ', A[I]);
  except
    on E: Exception do System.Writeln('char A[', I, ']: ', E.ClassName, ' ', E.Message);
  end;
end;
{$R-}
procedure Unchecked(const A: array of Integer; I: Integer);
begin
  System.Writeln('unchecked A[', I, '] = ', A[I]);
end;

begin
  R.A[0] := 10;
  R.A[1] := 11;
  R.A[2] := 12;
  R.After := 99;
  Read(R.A, 0);
  Read(R.A, 2);
  Read(R.A, 3);
  Read(R.A, -1);
  Read([5], 0);
  Read([5], 1);
  ReadBig(R.A, 2);
  ReadBig(R.A, 3);
  Big := $100000001;
  ReadBig(R.A, Big);
  ReadBig(R.A, -1);
  Write(R.A, 2);
  Write(R.A, 3);
  System.Writeln('after ', R.After);
  Value(R.A, 1);
  Value(R.A, 3);
  Strings(['a', 'b'], 1);
  Strings(['a', 'b'], 2);
  Consts([1, 'x'], 1);
  Consts([1, 'x'], 2);
  Constant([1, 2, 3]);
  Constant([1, 2]);
  Chars(['p', 'q'], 1);
  Chars(['p', 'q'], 5);
  SetLength(D, 2);
  D[0] := 4;
  D[1] := 5;
  Read(D, 1);
  Read(D, 2);
  Unchecked(R.A, 3);
  System.Writeln('done');
end.

(* Output:
read A[0] = 10
read A[2] = 12
read A[3] = read A[3]: ERangeError Range check error
read A[-1] = read A[-1]: ERangeError Range check error
read A[0] = 5
read A[1] = read A[1]: ERangeError Range check error
read big A[2] = 12
read big A[3] = read big A[3]: ERangeError Range check error
read big A[4294967297] = read big A[4294967297]: ERangeError Range check error
read big A[-1] = read big A[-1]: ERangeError Range check error
wrote A[2]
write A[3]: ERangeError Range check error
after 99
value A[1] = 12
value A[3]: ERangeError Range check error
string A[1] = b
string A[2] = string A[2]: ERangeError Range check error
const A[1].VType = 9
const A[2].VType = const A[2]: ERangeError Range check error
constant A[2] = 3
constant A[2] = constant A[2]: ERangeError Range check error
char A[1] = q
char A[5] = char A[5]: ERangeError Range check error
read A[1] = 5
read A[2] = read A[2]: ERangeError Range check error
unchecked A[3] = 99
done
*)
