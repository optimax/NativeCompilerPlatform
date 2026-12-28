program SystemFunctionWithoutParentheses;
{ A System function dcc64 37.0 compiles itself named without its parentheses, as a value, as a statement and as an
  argument (TO-DO-PAS "Native Pascal: @ of a System Routine or a Type and @ as No Use, as dcc64"): its parser wants the
  '(' at the token after the name, E2029 there, and nothing more is reported of the call; the next statement's error is
  reported. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

procedure Run;
var
  I: Integer;
  S: string;
  B: Boolean;
  C: Char;
  P: Pointer;
begin
  I := Length;
  I := Ord;
  S := Ord;
  B := Odd;
  I := Odd;
  C := Chr;
  I := High;
  I := Round;
  B := Assigned;
  I := Default;
  P := Ptr;
  I := Concat;
  I := System.Length;
  I := (Length);
  Length;
  SizeOf;
  Swap;
  FilePos;
  WriteLn(Length);
  WriteLn(Chr);
  WriteLn(GetTypeKind);
  WriteLn(TypeInfo);
  WriteLn(Abs, 1);
  repeat until Length;
  I := 'z';
end;

begin
  Run;
end.
