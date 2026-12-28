program StringBuilderRangeErrors;
{ TStringBuilder's errors as Delphi 13's (TO-DO-PAS "Native Pascal: TStringBuilder's Range Errors as Delphi 13's"), each
  method's checks and their order as dcc64 37.0's: an index outside the text ListIndexErrorMsg's text with the class's
  name and the range the method checks ('List index out of bounds (6).  TStringBuilder range is 0..5', '... is empty'),
  a negative argument 'Parameter StartIndex cannot be a negative value', a part past a character array's or a string's
  end 'Input buffer exceeded for StartIndex = 4, Count = 3', a capacity 'List capacity out of bounds (N)', and a
  MaxCapacity not above 0 'Range check error'; nothing checked where Remove's, Replace's or ToString's count is 0;
  Insert of a whole character array its #0s too. }
uses
  System.SysUtils;

type
  TMyBuilder = class(TStringBuilder);

var
  SB: TStringBuilder;

procedure Raises(const What: string; P: TProc);
begin
  SB := TStringBuilder.Create('abcdef');
  try
    try
      P;
      WriteLn(What, ': none [', SB.ToString, '] ', SB.Length, ' ', SB.Capacity);
    except
      on E: Exception do
        WriteLn(What, ': ', E.ClassName, ' ', E.Message);
    end;
  finally
    SB.Free;
  end;
end;

procedure Made(const What: string; P: TFunc<TStringBuilder>);
var
  B: TStringBuilder;
begin
  try
    B := P;
    WriteLn(What, ': none [', B.ToString, '] ', B.Length, ' ', B.Capacity, ' ', B.MaxCapacity);
    B.Free;
  except
    on E: Exception do
      WriteLn(What, ': ', E.ClassName, ' ', E.Message);
  end;
end;

var
  A, Big: TCharArray;
  C: Char;
  D: Double;
  M: TMyBuilder;
begin
  SetLength(A, 4);
  A[0] := 'w'; A[1] := 'x'; A[2] := 'y'; A[3] := 'z';
  SetLength(Big, 20);
  D := 1.5;
  WriteLn('-- constructors and capacity');
  Made('Create(-1)', function: TStringBuilder begin Result := TStringBuilder.Create(-1); end);
  Made('Create(0)', function: TStringBuilder begin Result := TStringBuilder.Create(0); end);
  Made('Create(-1,10)', function: TStringBuilder begin Result := TStringBuilder.Create(-1, 10); end);
  Made('Create(11,10)', function: TStringBuilder begin Result := TStringBuilder.Create(11, 10); end);
  Made('Create(5,-1)', function: TStringBuilder begin Result := TStringBuilder.Create(5, -1); end);
  Made('Create(0,0)', function: TStringBuilder begin Result := TStringBuilder.Create(0, 0); end);
  Made('Create(-1,0)', function: TStringBuilder begin Result := TStringBuilder.Create(-1, 0); end);
  Made('Create(0,1)', function: TStringBuilder begin Result := TStringBuilder.Create(0, 1); end);
  Made('Create(s,-1)', function: TStringBuilder begin Result := TStringBuilder.Create('abc', -1); end);
  Made('Create(s,1)', function: TStringBuilder begin Result := TStringBuilder.Create('abc', 1); end);
  Made('Create(s,-1,2,5)', function: TStringBuilder begin Result := TStringBuilder.Create('abc', -1, 2, 5); end);
  Made('Create(s,-5,3,5)', function: TStringBuilder begin Result := TStringBuilder.Create('abc', -5, 3, 5); end);
  Made('Create(s,1,-1,5)', function: TStringBuilder begin Result := TStringBuilder.Create('abc', 1, -1, 5); end);
  Made('Create(s,1,5,5)', function: TStringBuilder begin Result := TStringBuilder.Create('abc', 1, 5, 5); end);
  Made('Create(s,5,1,5)', function: TStringBuilder begin Result := TStringBuilder.Create('abc', 5, 1, 5); end);
  Made('Create(s,0,2,0)', function: TStringBuilder begin Result := TStringBuilder.Create('abc', 0, 2, 0); end);
  Made('Create(s,1,1,-1)', function: TStringBuilder begin Result := TStringBuilder.Create('abc', 1, 1, -1); end);
  Made('Create(10,10)+11', function: TStringBuilder
    begin
      Result := TStringBuilder.Create(10, 10); Result.Append('12345678901');
    end);
  Made('Create(4,12)+10+3', function: TStringBuilder
    begin
      Result := TStringBuilder.Create(4, 12); Result.Append('1234567890'); Result.Append('123');
    end);
  Made('Create(4,12)+7+3', function: TStringBuilder
    begin
      Result := TStringBuilder.Create(4, 12); Result.Append('1234567'); Result.Append('123');
    end);
  Made('Create(4,12)+c13', function: TStringBuilder
    begin
      Result := TStringBuilder.Create(4, 12); Result.Append('x', 13);
    end);
  Made('Create(4,12)+i', function: TStringBuilder
    begin
      Result := TStringBuilder.Create(4, 12); Result.Append('12345678901'); Result.Append(42);
    end);
  Made('Create(4,12)Ins', function: TStringBuilder
    begin
      Result := TStringBuilder.Create(4, 12); Result.Append('12345678901'); Result.Insert(0, 'ab');
    end);
  Made('Create(4,10)Cap11', function: TStringBuilder
    begin
      Result := TStringBuilder.Create(4, 10); Result.Capacity := 11;
    end);
  Made('Create(4,10)Cap10', function: TStringBuilder
    begin
      Result := TStringBuilder.Create(4, 10); Result.Capacity := 10;
    end);
  Made('Create(4,10)Len11', function: TStringBuilder
    begin
      Result := TStringBuilder.Create(4, 10); Result.Length := 11;
    end);
  Made('Create(4,10)Ens11', function: TStringBuilder
    begin
      Result := TStringBuilder.Create(4, 10); Result.EnsureCapacity(11);
    end);
  Made('Create(4,10)Ens10', function: TStringBuilder
    begin
      Result := TStringBuilder.Create(4, 10); Result.EnsureCapacity(10);
    end);
  Made('Create(4,10)Ens-2', function: TStringBuilder
    begin
      Result := TStringBuilder.Create(4, 10); Result.EnsureCapacity(-2);
    end);
  Made('Create(4,10)Clear', function: TStringBuilder
    begin
      Result := TStringBuilder.Create(4, 10); Result.Append('12345678'); Result.Clear;
    end);
  Made('Create(4,10)ToStr', function: TStringBuilder
    begin
      Result := TStringBuilder.Create(4, 10); Result.Append('12345678'); Result.ToString(True);
    end);
  Raises('Capacity:=3', procedure begin SB.Capacity := 3; end);
  Raises('Capacity:=-1', procedure begin SB.Capacity := -1; end);
  Raises('Capacity:=6', procedure begin SB.Capacity := 6; end);
  Raises('EnsureCapacity(-1)', procedure begin WriteLn(SB.EnsureCapacity(-1)); end);
  Raises('EnsureCapacity(40)', procedure begin WriteLn(SB.EnsureCapacity(40)); end);
  Raises('Length:=-1', procedure begin SB.Length := -1; end);
  Raises('Length:=3', procedure begin SB.Length := 3; end);
  Raises('Append(20)', procedure begin SB.Append('12345678901234567890'); end);
  Raises('Insert(0,11)', procedure begin SB.Insert(0, '12345678901'); end);

  WriteLn('-- characters');
  Raises('Chars[-1]', procedure begin C := SB.Chars[-1]; end);
  Raises('Chars[6]', procedure begin C := SB.Chars[6]; end);
  Raises('Chars[100]', procedure begin C := SB.Chars[100]; end);
  Raises('Chars[-1]:=', procedure begin SB.Chars[-1] := 'q'; end);
  Raises('Chars[6]:=', procedure begin SB.Chars[6] := 'q'; end);
  Raises('Empty Chars[0]', procedure begin SB.Clear; C := SB.Chars[0]; end);
  Raises('Empty Chars[0]:=', procedure begin SB.Clear; SB.Chars[0] := 'q'; end);
  M := TMyBuilder.Create('abc');
  try
    C := M.Chars[5];
  except
    on E: Exception do
      WriteLn('My Chars[5]: ', E.ClassName, ' ', E.Message);
  end;
  try
    M.Insert(9, 'q');
  except
    on E: Exception do
      WriteLn('My Insert(9): ', E.ClassName, ' ', E.Message);
  end;
  M.Free;

  WriteLn('-- Append');
  Raises('Append(c,-1)', procedure begin SB.Append('q', -1); end);
  Raises('Append(s,-1)', procedure begin SB.Append('xyz', -1); end);
  Raises('Append(s,-1,1)', procedure begin SB.Append('xyz', -1, 1); end);
  Raises('Append(s,-1,0)', procedure begin SB.Append('xyz', -1, 0); end);
  Raises('Append(s,-2,-1)', procedure begin SB.Append('xyz', -2, -1); end);
  Raises('Append(s,1,-2)', procedure begin SB.Append('xyz', 1, -2); end);
  Raises('Append(s,1,5)', procedure begin SB.Append('xyz', 1, 5); end);
  Raises('Append(s,0,4)', procedure begin SB.Append('xyz', 0, 4); end);
  Raises('Append(s,4)', procedure begin SB.Append('xyz', 4); end);
  Raises('Append(s,4,0)', procedure begin SB.Append('xyz', 4, 0); end);
  Raises('Append(s,5,1)', procedure begin SB.Append('xyz', 5, 1); end);
  Raises('Append(e,1)', procedure begin SB.Append('', 1); end);
  Raises('Append(e,0,1)', procedure begin SB.Append('', 0, 1); end);
  Raises('Append(a,-1,1)', procedure begin SB.Append(A, -1, 1); end);
  Raises('Append(a,-1,-1)', procedure begin SB.Append(A, -1, -1); end);
  Raises('Append(a,1,-1)', procedure begin SB.Append(A, 1, -1); end);
  Raises('Append(a,1,4)', procedure begin SB.Append(A, 1, 4); end);
  Raises('Append(a,4,0)', procedure begin SB.Append(A, 4, 0); end);
  Raises('Append(a,5,0)', procedure begin SB.Append(A, 5, 0); end);
  Raises('Append(a,6,-2)', procedure begin SB.Append(A, 6, -2); end);

  WriteLn('-- Insert');
  Raises('Insert(-1,s)', procedure begin SB.Insert(-1, 'q'); end);
  Raises('Insert(6,s)', procedure begin SB.Insert(6, 'q'); end);
  Raises('Insert(7,empty)', procedure begin SB.Insert(7, ''); end);
  Raises('Insert(7,i)', procedure begin SB.Insert(7, 42); end);
  Raises('Insert(-2,b)', procedure begin SB.Insert(-2, True); end);
  Raises('Insert(9,d)', procedure begin SB.Insert(9, D); end);
  Raises('Insert(9,a)', procedure begin SB.Insert(9, A); end);
  Raises('Insert(1,s,-1)', procedure begin SB.Insert(1, 'q', -1); end);
  Raises('Insert(-1,s,0)', procedure begin SB.Insert(-1, 'q', 0); end);
  Raises('Insert(7,s,1)', procedure begin SB.Insert(7, 'q', 1); end);
  Raises('Insert(1,s,3)', procedure begin SB.Insert(1, 'pq', 3); end);
  Raises('Insert(-1,a,-1,1)', procedure begin SB.Insert(-1, A, -1, 1); end);
  Raises('Insert(9,a,9,1)', procedure begin SB.Insert(9, A, 9, 1); end);
  Raises('Insert(1,a,-1,-1)', procedure begin SB.Insert(1, A, -1, -1); end);
  Raises('Insert(1,a,5,-1)', procedure begin SB.Insert(1, A, 5, -1); end);
  Raises('Insert(1,a,1,4)', procedure begin SB.Insert(1, A, 1, 4); end);
  Raises('Insert(1,a,4,0)', procedure begin SB.Insert(1, A, 4, 0); end);
  Raises('Insert(1,a,5,0)', procedure begin SB.Insert(1, A, 5, 0); end);
  Raises('Empty Insert(1,s)', procedure begin SB.Clear; SB.Insert(1, 'q'); end);
  A[2] := #0;
  Raises('Insert(1,a) with #0', procedure begin SB.Insert(1, A); WriteLn(Ord(SB[3])); SB.Replace(#0, '0'); end);
  Raises('Append(a) with #0', procedure begin SB.Append(A); end);
  A[2] := 'y';

  WriteLn('-- Remove, Replace and ToString');
  Raises('Remove(-1,1)', procedure begin SB.Remove(-1, 1); end);
  Raises('Remove(1,-1)', procedure begin SB.Remove(1, -1); end);
  Raises('Remove(-1,-1)', procedure begin SB.Remove(-1, -1); end);
  Raises('Remove(-1,0)', procedure begin SB.Remove(-1, 0); end);
  Raises('Remove(4,3)', procedure begin SB.Remove(4, 3); end);
  Raises('Remove(5,1)', procedure begin SB.Remove(5, 1); end);
  Raises('Remove(7,0)', procedure begin SB.Remove(7, 0); end);
  Raises('Remove(8,1)', procedure begin SB.Remove(8, 1); end);
  Raises('Remove(0,7)', procedure begin SB.Remove(0, 7); end);
  Raises('Empty Remove(0,1)', procedure begin SB.Clear; SB.Remove(0, 1); end);
  Raises('Replace(c,-1,1)', procedure begin SB.Replace('a', 'q', -1, 1); end);
  Raises('Replace(c,1,-1)', procedure begin SB.Replace('a', 'q', 1, -1); end);
  Raises('Replace(c,-1,0)', procedure begin SB.Replace('a', 'q', -1, 0); end);
  Raises('Replace(c,4,3)', procedure begin SB.Replace('a', 'q', 4, 3); end);
  Raises('Replace(c,7,0)', procedure begin SB.Replace('a', 'q', 7, 0); end);
  Raises('Replace(c,8,1)', procedure begin SB.Replace('a', 'q', 8, 1); end);
  Raises('Replace(c,5,1)', procedure begin SB.Replace('f', 'q', 5, 1); end);
  Raises('Empty Replace(c,0,1)', procedure begin SB.Clear; SB.Replace('a', 'b', 0, 1); end);
  Raises('Replace(s,-1,1)', procedure begin SB.Replace('ab', 'q', -1, 1); end);
  Raises('Replace(s,1,-1)', procedure begin SB.Replace('ab', 'q', 1, -1); end);
  Raises('Replace(s,-1,-1)', procedure begin SB.Replace('ab', 'q', -1, -1); end);
  Raises('Replace(s,-1,0)', procedure begin SB.Replace('ab', 'q', -1, 0); end);
  Raises('Replace(s,4,3)', procedure begin SB.Replace('ab', 'q', 4, 3); end);
  Raises('Replace(s,7,0)', procedure begin SB.Replace('ab', 'q', 7, 0); end);
  Raises('Replace(s,8,1)', procedure begin SB.Replace('ab', 'q', 8, 1); end);
  Raises('Replace(s,0,6)', procedure begin SB.Replace('ab', 'xyz', 0, 6); end);
  Raises('Replace(f,q,5,2)', procedure begin SB.Replace('f', 'q', 5, 2); end);
  Raises('Replace(f,q,6,1)', procedure begin SB.Replace('f', 'q', 6, 1); end);
  Raises('Replace(f,xy,5,2)', procedure begin SB.Replace('f', 'xy', 5, 2); end);
  Raises('Replace(f,e,5,2)', procedure begin SB.Replace('f', '', 5, 2); end);
  Raises('Replace(ef,q,5,2)', procedure begin SB.Replace('ef', 'q', 5, 2); end);
  Raises('Replace(f,xy,0,6)', procedure begin SB.Replace('f', 'xy', 0, 6); end);
  Raises('Replace(empty,-1,1)', procedure begin SB.Replace('', 'q', -1, 1); end);
  Raises('Empty Replace(s,0,1)', procedure begin SB.Clear; SB.Replace('a', 'b', 0, 1); end);
  Raises('ToString(-1,1)', procedure begin WriteLn(SB.ToString(-1, 1)); end);
  Raises('ToString(1,-1)', procedure begin WriteLn(SB.ToString(1, -1)); end);
  Raises('ToString(-1,-1)', procedure begin WriteLn(SB.ToString(-1, -1)); end);
  Raises('ToString(4,3)', procedure begin WriteLn(SB.ToString(4, 3)); end);
  Raises('ToString(9,0)', procedure begin WriteLn(SB.ToString(9, 0)); end);
  Raises('ToString(-1,0)', procedure begin WriteLn(SB.ToString(-1, 0)); end);
  Raises('ToString(8,1)', procedure begin WriteLn(SB.ToString(8, 1)); end);
  Raises('ToString(0,7)', procedure begin WriteLn(SB.ToString(0, 7)); end);
  Raises('Empty ToString(0,1)', procedure begin SB.Clear; WriteLn(SB.ToString(0, 1)); end);

  WriteLn('-- CopyTo');
  Raises('CopyTo(-1,a,0,1)', procedure begin SB.CopyTo(-1, A, 0, 1); end);
  Raises('CopyTo(-2,a,0,1)', procedure begin SB.CopyTo(-2, A, 0, 1); end);
  Raises('CopyTo(-1,a,0,0)', procedure begin SB.CopyTo(-1, A, 0, 0); end);
  Raises('CopyTo(1,a,0,-1)', procedure begin SB.CopyTo(1, A, 0, -1); end);
  Raises('CopyTo(-1,a,0,-1)', procedure begin SB.CopyTo(-1, A, 0, -1); end);
  Raises('CopyTo(1,a,9,-1)', procedure begin SB.CopyTo(1, A, 9, -1); end);
  Raises('CopyTo(1,a,-1,1)', procedure begin SB.CopyTo(1, A, -1, 1); end);
  Raises('CopyTo(8,a,-1,1)', procedure begin SB.CopyTo(8, A, -1, 1); end);
  Raises('CopyTo(1,a,2,3)', procedure begin SB.CopyTo(1, A, 2, 3); end);
  Raises('CopyTo(1,a,5,0)', procedure begin SB.CopyTo(1, A, 5, 0); end);
  Raises('CopyTo(8,a,9,1)', procedure begin SB.CopyTo(8, A, 9, 1); end);
  Raises('CopyTo(4,a,0,3)', procedure begin SB.CopyTo(4, A, 0, 3); end);
  Raises('CopyTo(5,a,0,1)', procedure begin SB.CopyTo(5, A, 0, 1); end);
  Raises('CopyTo(6,a,0,1)', procedure begin SB.CopyTo(6, A, 0, 1); end);
  Raises('CopyTo(7,a,0,0)', procedure begin SB.CopyTo(7, A, 0, 0); end);
  Raises('CopyTo(2,big,0,10)', procedure begin SB.CopyTo(2, Big, 0, 10); end);
  Raises('Empty CopyTo(0,a,0,1)', procedure begin SB.Clear; SB.CopyTo(0, A, 0, 1); end);
  for C in A do
    Write(C);
  WriteLn;
end.
(* Output:
-- constructors and capacity
Create(-1): ERangeError List capacity out of bounds (-1)
Create(0): none [] 0 0 2147483647
Create(-1,10): ERangeError List capacity out of bounds (-1)
Create(11,10): ERangeError List capacity out of bounds (11)
Create(5,-1): ERangeError Range check error
Create(0,0): ERangeError Range check error
Create(-1,0): ERangeError Range check error
Create(0,1): none [] 0 0 1
Create(s,-1): ERangeError List capacity out of bounds (-1)
Create(s,1): none [abc] 3 6 2147483647
Create(s,-1,2,5): none [ab] 2 5 2147483647
Create(s,-5,3,5): none [abc] 3 5 2147483647
Create(s,1,-1,5): none [] 0 5 2147483647
Create(s,1,5,5): none [bc] 2 5 2147483647
Create(s,5,1,5): none [] 0 5 2147483647
Create(s,0,2,0): none [ab] 2 4 2147483647
Create(s,1,1,-1): ERangeError List capacity out of bounds (-1)
Create(10,10)+11: ERangeError List capacity out of bounds (10)
Create(4,12)+10+3: ERangeError List capacity out of bounds (12)
Create(4,12)+7+3: none [1234567123] 10 12 12
Create(4,12)+c13: ERangeError List capacity out of bounds (12)
Create(4,12)+i: ERangeError List capacity out of bounds (12)
Create(4,12)Ins: ERangeError List capacity out of bounds (13)
Create(4,10)Cap11: ERangeError List capacity out of bounds (11)
Create(4,10)Cap10: none [] 0 10 10
Create(4,10)Len11: ERangeError List capacity out of bounds (11)
Create(4,10)Ens11: ERangeError List index out of bounds (11).  TStringBuilder range is 0..10
Create(4,10)Ens10: none [] 0 10 10
Create(4,10)Ens-2: ERangeError List index out of bounds (-2).  TStringBuilder range is 0..10
Create(4,10)Clear: ERangeError List capacity out of bounds (16)
Create(4,10)ToStr: none [12345678] 8 8 10
Capacity:=3: ERangeError List capacity out of bounds (3)
Capacity:=-1: ERangeError List capacity out of bounds (-1)
Capacity:=6: none [abcdef] 6 6
EnsureCapacity(-1): ERangeError List index out of bounds (-1).  TStringBuilder range is 0..2147483647
40
EnsureCapacity(40): none [abcdef] 6 40
Length:=-1: ERangeError Parameter Value cannot be a negative value
Length:=3: none [abc] 3 16
Append(20): none [abcdef12345678901234567890] 26 52
Insert(0,11): none [12345678901abcdef] 17 24
-- characters
Chars[-1]: ERangeError Parameter Index cannot be a negative value
Chars[6]: ERangeError List index out of bounds (6).  TStringBuilder range is 0..5
Chars[100]: ERangeError List index out of bounds (100).  TStringBuilder range is 0..5
Chars[-1]:=: ERangeError Parameter Index cannot be a negative value
Chars[6]:=: ERangeError List index out of bounds (6).  TStringBuilder range is 0..5
Empty Chars[0]: ERangeError List index out of bounds (0).  TStringBuilder is empty
Empty Chars[0]:=: ERangeError List index out of bounds (0).  TStringBuilder is empty
My Chars[5]: ERangeError List index out of bounds (5).  TMyBuilder range is 0..2
My Insert(9): ERangeError List index out of bounds (9).  TMyBuilder range is 0..3
-- Append
Append(c,-1): none [abcdef] 6 16
Append(s,-1): ERangeError List index out of bounds (-1).  TStringBuilder is empty
Append(s,-1,1): ERangeError List index out of bounds (-1).  TStringBuilder range is 0..2
Append(s,-1,0): ERangeError List index out of bounds (-1).  TStringBuilder range is 0..3
Append(s,-2,-1): ERangeError List index out of bounds (-2).  TStringBuilder is empty
Append(s,1,-2): none [abcdefyz] 8 16
Append(s,1,5): ERangeError List index out of bounds (1).  TStringBuilder is empty
Append(s,0,4): ERangeError List index out of bounds (0).  TStringBuilder is empty
Append(s,4): none [abcdef] 6 16
Append(s,4,0): ERangeError List index out of bounds (4).  TStringBuilder range is 0..3
Append(s,5,1): ERangeError List index out of bounds (5).  TStringBuilder range is 0..2
Append(e,1): none [abcdef] 6 16
Append(e,0,1): ERangeError List index out of bounds (0).  TStringBuilder is empty
Append(a,-1,1): ERangeError List index out of bounds (-1).  TStringBuilder range is 0..3
Append(a,-1,-1): ERangeError List index out of bounds (-1).  TStringBuilder range is 0..5
Append(a,1,-1): none [abcdef] 6 16
Append(a,1,4): ERangeError List index out of bounds (1).  TStringBuilder range is 0..0
Append(a,4,0): none [abcdef] 6 16
Append(a,5,0): ERangeError List index out of bounds (5).  TStringBuilder range is 0..4
Append(a,6,-2): none [abcdef] 6 16
-- Insert
Insert(-1,s): ERangeError List index out of bounds (-1).  TStringBuilder range is 0..6
Insert(6,s): none [abcdefq] 7 16
Insert(7,empty): ERangeError List index out of bounds (7).  TStringBuilder range is 0..6
Insert(7,i): ERangeError List index out of bounds (7).  TStringBuilder range is 0..6
Insert(-2,b): ERangeError List index out of bounds (-2).  TStringBuilder range is 0..6
Insert(9,d): ERangeError List index out of bounds (9).  TStringBuilder range is 0..6
Insert(9,a): ERangeError List index out of bounds (9).  TStringBuilder range is 0..6
Insert(1,s,-1): none [abcdef] 6 16
Insert(-1,s,0): none [abcdef] 6 16
Insert(7,s,1): ERangeError List index out of bounds (7).  TStringBuilder range is 0..6
Insert(1,s,3): none [apqpqpqbcdef] 12 16
Insert(-1,a,-1,1): ERangeError List index out of bounds (-1).  TStringBuilder range is 0..6
Insert(9,a,9,1): ERangeError List index out of bounds (9).  TStringBuilder range is 0..6
Insert(1,a,-1,-1): ERangeError Parameter StartIndex cannot be a negative value
Insert(1,a,5,-1): ERangeError Parameter CharCount cannot be a negative value
Insert(1,a,1,4): ERangeError Input buffer exceeded for StartIndex = 1, CharCount = 4
Insert(1,a,4,0): none [abcdef] 6 16
Insert(1,a,5,0): ERangeError Input buffer exceeded for StartIndex = 5, CharCount = 0
Empty Insert(1,s): ERangeError List index out of bounds (1).  TStringBuilder range is 0..0
0
Insert(1,a) with #0: none [awx0zbcdef] 10 16
Append(a) with #0: none [abcdefwx] 8 16
-- Remove, Replace and ToString
Remove(-1,1): ERangeError Parameter StartIndex cannot be a negative value
Remove(1,-1): ERangeError Parameter RemLength cannot be a negative value
Remove(-1,-1): ERangeError Parameter StartIndex cannot be a negative value
Remove(-1,0): none [abcdef] 6 16
Remove(4,3): ERangeError List index out of bounds (6).  TStringBuilder range is 0..5
Remove(5,1): none [abcde] 5 16
Remove(7,0): none [abcdef] 6 16
Remove(8,1): ERangeError List index out of bounds (8).  TStringBuilder range is 0..5
Remove(0,7): ERangeError List index out of bounds (6).  TStringBuilder range is 0..5
Empty Remove(0,1): ERangeError List index out of bounds (0).  TStringBuilder is empty
Replace(c,-1,1): ERangeError Parameter StartIndex cannot be a negative value
Replace(c,1,-1): ERangeError Parameter Count cannot be a negative value
Replace(c,-1,0): none [abcdef] 6 16
Replace(c,4,3): ERangeError List index out of bounds (6).  TStringBuilder range is 0..5
Replace(c,7,0): none [abcdef] 6 16
Replace(c,8,1): ERangeError List index out of bounds (8).  TStringBuilder range is 0..5
Replace(c,5,1): none [abcdeq] 6 16
Empty Replace(c,0,1): ERangeError List index out of bounds (0).  TStringBuilder is empty
Replace(s,-1,1): ERangeError Parameter StartIndex cannot be a negative value
Replace(s,1,-1): ERangeError Parameter Count cannot be a negative value
Replace(s,-1,-1): ERangeError Parameter StartIndex cannot be a negative value
Replace(s,-1,0): none [abcdef] 6 16
Replace(s,4,3): ERangeError Input buffer exceeded for StartIndex = 4, Count = 3
Replace(s,7,0): none [abcdef] 6 16
Replace(s,8,1): ERangeError Input buffer exceeded for StartIndex = 8, Count = 1
Replace(s,0,6): none [xyzcdef] 7 16
Replace(f,q,5,2): ERangeError List index out of bounds (6).  TStringBuilder range is 0..5
Replace(f,q,6,1): ERangeError List index out of bounds (6).  TStringBuilder range is 0..5
Replace(f,xy,5,2): ERangeError Input buffer exceeded for StartIndex = 5, Count = 2
Replace(f,e,5,2): ERangeError Input buffer exceeded for StartIndex = 5, Count = 2
Replace(ef,q,5,2): ERangeError Input buffer exceeded for StartIndex = 5, Count = 2
Replace(f,xy,0,6): none [abcdexy] 7 16
Replace(empty,-1,1): ERangeError Parameter StartIndex cannot be a negative value
Empty Replace(s,0,1): ERangeError List index out of bounds (0).  TStringBuilder is empty
ToString(-1,1): ERangeError Parameter StartIndex cannot be a negative value
ToString(1,-1): ERangeError Parameter StrLength cannot be a negative value
ToString(-1,-1): ERangeError Parameter StartIndex cannot be a negative value
ToString(4,3): ERangeError List index out of bounds (6).  TStringBuilder range is 0..5

ToString(9,0): none [abcdef] 6 16

ToString(-1,0): none [abcdef] 6 16
ToString(8,1): ERangeError List index out of bounds (8).  TStringBuilder range is 0..5
ToString(0,7): ERangeError List index out of bounds (6).  TStringBuilder range is 0..5
Empty ToString(0,1): ERangeError List index out of bounds (0).  TStringBuilder is empty
-- CopyTo
CopyTo(-1,a,0,1): ERangeError List index out of bounds (-1).  TStringBuilder range is 0..5
CopyTo(-2,a,0,1): ERangeError List index out of bounds (-2).  TStringBuilder range is 0..5
CopyTo(-1,a,0,0): none [abcdef] 6 16
CopyTo(1,a,0,-1): ERangeError Parameter Count cannot be a negative value
CopyTo(-1,a,0,-1): ERangeError Parameter Count cannot be a negative value
CopyTo(1,a,9,-1): ERangeError Parameter Count cannot be a negative value
CopyTo(1,a,-1,1): ERangeError Parameter DestinationIndex cannot be a negative value
CopyTo(8,a,-1,1): ERangeError Parameter DestinationIndex cannot be a negative value
CopyTo(1,a,2,3): ERangeError Input buffer exceeded for DestinationIndex = 2, Count = 3
CopyTo(1,a,5,0): ERangeError Input buffer exceeded for DestinationIndex = 5, Count = 0
CopyTo(8,a,9,1): ERangeError Input buffer exceeded for DestinationIndex = 9, Count = 1
CopyTo(4,a,0,3): ERangeError List index out of bounds (6).  TStringBuilder range is 0..5
CopyTo(5,a,0,1): none [abcdef] 6 16
CopyTo(6,a,0,1): ERangeError List index out of bounds (6).  TStringBuilder range is 0..5
CopyTo(7,a,0,0): none [abcdef] 6 16
CopyTo(2,big,0,10): ERangeError List index out of bounds (11).  TStringBuilder range is 0..5
Empty CopyTo(0,a,0,1): ERangeError List index out of bounds (0).  TStringBuilder is empty
fxyz
*)
