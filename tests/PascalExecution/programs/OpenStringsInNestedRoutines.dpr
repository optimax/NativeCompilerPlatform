program OpenStringsInNestedRoutines;

{ An open string parameter used in a routine nested in its routine (TO-DO-PAS "Native Pascal: An Open String Parameter
  Used in a Nested Routine"): the nested routine, and one nested in it, reads and writes the caller's variable, no more
  than its greatest length, and High and SizeOf of it are the argument's, as dcc64 37.0 compiles them: an assignment, a
  character written, Insert, Delete, Str, SetLength, the parameter given on to another open string, a var ShortString
  parameter under $P+ and an OpenString one, in a routine and in a method. dcc64's output. }

{$APPTYPE CONSOLE}
{$P+}

type
  TBox = class
    procedure Fill(var S: ShortString);
  end;

procedure Append(var T: OpenString; const Part: ShortString);
begin
  T := T + Part;
end;

procedure Work(var S: OpenString);

  procedure Show(const Step: string);
  begin
    Writeln(Step, ': ', S, ' len ', Length(S), ' high ', High(S), ' size ', SizeOf(S));
  end;

  procedure Grow(const Part: ShortString);
  begin
    S := S + Part;
  end;

  function Last: AnsiChar;
  begin
    Result := S[Length(S)];
  end;

  procedure Deeper;

    procedure Deepest;
    begin
      S := 'deep';
      Show('deepest');
      Append(S, '-0123456789');
      Show('appended');
    end;

  begin
    Deepest;
  end;

  procedure Edit;
  begin
    Insert('<>', S, 2);
    Show('insert');
    Delete(S, 1, 1);
    Show('delete');
    Str(12345678, S);
    Show('str');
    SetLength(S, 3);
    Show('setlength');
    S[1] := 'Q';
    Show('char');
  end;

begin
  Show('start');
  Grow('xyz');
  Show('grow');
  Grow('0123456789');
  Show('grow');
  Writeln('last ', Last);
  Deeper;
  Edit;
end;

procedure TBox.Fill(var S: ShortString);

  procedure Inner;
  begin
    S := S + '!';
    Writeln('inner ', S, ' high ', High(S), ' size ', SizeOf(S));
  end;

begin
  Inner;
  Inner;
end;

var
  S5: string[5];
  S10: string[10];
  S255: ShortString;
  Box: TBox;
begin
  S5 := 'ab';
  Work(S5);
  Writeln(S5);
  S10 := 'hello';
  Work(S10);
  Writeln(S10);
  S255 := 'long';
  Work(S255);
  Writeln(S255);
  Box := TBox.Create;
  S5 := 'pqr';
  Box.Fill(S5);
  Writeln(S5);
  S255 := 'pqr';
  Box.Fill(S255);
  Writeln(S255);
  Box.Free;
end.

(* Output:
start: ab len 2 high 5 size 6
grow: abxyz len 5 high 5 size 6
grow: abxyz len 5 high 5 size 6
last z
deepest: deep len 4 high 5 size 6
appended: deep- len 5 high 5 size 6
insert: d<>ee len 5 high 5 size 6
delete: <>ee len 4 high 5 size 6
str: 12345 len 5 high 5 size 6
setlength: 123 len 3 high 5 size 6
char: Q23 len 3 high 5 size 6
Q23
start: hello len 5 high 10 size 11
grow: helloxyz len 8 high 10 size 11
grow: helloxyz01 len 10 high 10 size 11
last 1
deepest: deep len 4 high 10 size 11
appended: deep-01234 len 10 high 10 size 11
insert: d<>eep-012 len 10 high 10 size 11
delete: <>eep-012 len 9 high 10 size 11
str: 12345678 len 8 high 10 size 11
setlength: 123 len 3 high 10 size 11
char: Q23 len 3 high 10 size 11
Q23
start: long len 4 high 255 size 256
grow: longxyz len 7 high 255 size 256
grow: longxyz0123456789 len 17 high 255 size 256
last 9
deepest: deep len 4 high 255 size 256
appended: deep-0123456789 len 15 high 255 size 256
insert: d<>eep-0123456789 len 17 high 255 size 256
delete: <>eep-0123456789 len 16 high 255 size 256
str: 12345678 len 8 high 255 size 256
setlength: 123 len 3 high 255 size 256
char: Q23 len 3 high 255 size 256
Q23
inner pqr! high 5 size 6
inner pqr!! high 5 size 6
pqr!!
inner pqr! high 255 size 256
inner pqr!! high 255 size 256
pqr!!
*)
