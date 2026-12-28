program SystemStringType;
{ System.String and System.string, the reserved word string after the unit System's name, as a type: Pascal's string, as
  dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: System.String Read as string, as dcc64's"): a type's alias, a dynamic
  array's element, a pointer's target, a record's field, a typed constant, a variable, a generic type's argument, a parameter
  of each kind and a result, a typecast, SizeOf, Default and TypeInfo; System.&String the same; a var parameter of string given
  a System.String and one of System.string given a string, one type; and a reserved word after a type's name read as the name
  of its nested type (TBox.string, of TBox's &string). The core's System, where the build has the native core, is checked by
  tests\FrontendContract's section 24 (NamesSystemString). }
{$APPTYPE CONSOLE}

type
  TS = System.String;
  TA = array of System.string;
  PS = ^System.String;
  TRec = record
    Name: System.String;
  end;
  TBox = record
  type
    &string = Integer;
  var
    Count: TBox.string;
  end;

const
  C: System.String = 'typed';

var
  S: System.String;
  T: System.string;
  U: TS;
  E: System.&String;
  A: TA;
  Q: PS;
  R: TRec;
  L: TArray<System.String>;
  B: TBox;
  P: PChar;

procedure Show(const A: System.String; var B: System.string; C: System.STRING);
begin
  WriteLn(A, ' ', B, ' ', C);
  B := B + '!';
end;

procedure Plain(var V: string);
begin
  V := V + '?';
end;

function Make(N: Integer): System.String;
begin
  Result := 'made' + Chr(Ord('0') + N);
end;

begin
  S := 'one';
  T := 'two';
  U := 'three';
  E := 'escaped';
  SetLength(A, 1);
  A[0] := 'four';
  R.Name := 'five';
  Show(S, T, U);
  Plain(S);
  Plain(E);
  WriteLn(S, ' ', T, ' ', E, ' ', A[0], ' ', R.Name, ' ', Make(3), ' ', C);
  P := 'cast';
  S := System.String(P);
  Q := @S;
  L := ['generic'];
  B.Count := 5;
  WriteLn(Q^, ' ', Length(System.string(P)), ' ', SizeOf(System.String), ' ', SizeOf(S), ' ', L[0], ' ', B.Count, ' ', SizeOf(TBox.string));
  WriteLn(Default(System.String) = '', ' ', TypeInfo(System.String) = TypeInfo(string));
end.

(* Output:
one two three
one? two! escaped? four five made3 typed
cast 4 8 8 generic 5 4
TRUE TRUE
*)
