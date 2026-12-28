program ListErrorsInOperands;
{ Where dcc64 37.0 checks a bracketed list's elements after its first error and where it stops there (TO-DO-PAS
  "Native Pascal: A List's Elements Checked After Its First E2010", its probes): it goes on in a list that is a left
  operand, a comparison's operand, in parentheses, or given to a set parameter or another of no array, whose type it
  then checks against the set the list leaves (E2010 naming the parameter's type and 'Set'); it stops in the right
  operand of +, -, * or in, in -'s operand, in a for-in loop's list, and in a list with a range given to a dynamic
  array. Its flood control leaves out an error within 10 columns of the one before it on its line. Written for these
  checks. }
{$APPTYPE CONSOLE}

type
  TCharSet = set of AnsiChar;
  TByteSet = set of Byte;

var
  S: string;
  CS: TCharSet;
  C: AnsiChar;
  I: Integer;
  B: Boolean;
  DA: TArray<Integer>;

procedure TakeSet(const X: TCharSet);
begin
end;

procedure TakeBytes(X: TByteSet);
begin
end;

procedure TakeInt(X: Integer);
begin
end;

begin
  S := ['a', 1, 2, 3, 4, 5, 6, 7] + ['b', 1, 2, 3, 4, 5, 6, 7];
  CS := CS + ['a', 1, 2, 3, 4, 5, 6, 7];
  CS := CS * ['a', 1, 2, 3, 4, 5, 6, 7];
  CS := CS + (['a', 1, 2, 3, 4, 5, 6, 7]);
  CS := -['a', 1, 2, 3, 4, 5, 6, 7];
  if C in ['a', I, 2, 3, 4, 5, 6, 7] then Writeln;
  B := CS = ['a', 1, 2, 3, 4, 5, 6, 7];
  B := CS <= ['a', 1, 2, 3, 4, 5, 6, 7];
  for I in ['a', 1..2, 3, 4, 5, 6, 7, 8] do Writeln(I);
  DA := ['x', 1..2, 3, 4, 5, 6, 7];
  TakeSet(['a', 1, 2, 3, 4, 5, 6, 7]);
  TakeSet(['a', I,                 'b']);
  TakeBytes(['a', 1]                  );
  TakeInt(['a', 1]                  );
  TakeInt(['a', I]                  );
  Writeln(S, B, Length(DA));
end.
