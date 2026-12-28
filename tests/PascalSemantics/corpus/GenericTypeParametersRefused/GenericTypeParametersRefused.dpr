program GenericTypeParametersRefused;
{ A generic type's declaration of a type that takes no type parameters, as dcc64 37.0 reports it (TO-DO-PAS "Native
  Pascal: A Type Declaration's Last Errors, as dcc64"): E2508 at the type's first token, the type read, its semicolon
  "Declaration expected" by the rule for errors close together and the declarations after it in the section skipped,
  but after a class reference type; a record, a class, an interface, a procedural type and an array take them. Written
  for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TA<T> = Integer;
  TSkipped = Foo;
type
  TB<T> = set of Byte;
type
  TC<T>
    =
    type
    Integer
    ;
type
  TD<T> = Integer (5);
  TSkippedToo = Foo;
type
  TE<T> = AnsiString(1252);
type
  TF<T> = type TArray<T>;
type
  TG<T> = Integer Foo;
type
  TH<T> = class of TObject;
  TI<T> = ^T;
type
  TJ<T> = string[5];
type
  TK<T> = array of T;
  TL<T> = record X: T; end;
  TM<T> = reference to procedure(X: T);
  TAfter = Integer;

var
  I: Integer;
  X: TAfter;

begin
  I := 'a';
  X := 'b';
end.
