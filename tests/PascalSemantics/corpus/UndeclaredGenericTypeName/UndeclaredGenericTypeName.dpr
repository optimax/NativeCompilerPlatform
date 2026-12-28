program UndeclaredGenericTypeName;
{ A generic type's name no scope declares, named with its arity in E2003, as dcc64 37.0 names it (TO-DO-PAS "Native
  Pascal: A Type Declaration's Last Errors, as dcc64"): 'Foo<>', 'Bar<,>', in a type's declaration and a variable's.
  Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TA = Foo<Integer>;
  TB = Bar<Integer, Byte>;

var
  V: Baz<Integer>;
  W: Qux<Integer, Byte, Word>;
  I: Integer;

begin
  I := 'a';
end.
