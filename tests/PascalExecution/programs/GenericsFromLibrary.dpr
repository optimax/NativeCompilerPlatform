program GenericsFromLibrary;
{ A unit's generics instantiated by a program (TO-DO-PAS "Native Pascal: Exported Generics as Templates"), built from the
  unit's source and against its .nlib, alone: a generic stack of integers and of strings, a generic record, a generic
  interface, a generic method of a class that is not generic, and a constructor constraint met by the program's class, each
  using what the unit's implementation section declares. }

uses
  SysUtils, LibraryGenerics;

type
  TThing = class
    Name: string;
    constructor Create;
  end;

constructor TThing.Create;
begin
  Name := 'thing';
end;

var
  Ints: TStack<Integer>;
  Names: TStack<string>;
  Pair: TPair<Integer, string>;
  Swapped: TPair<string, Integer>;
  Getter: IGetter<Double>;
  Words: TArray<string>;
  Thing: TThing;
  I: Integer;
begin
  Ints := TStack<Integer>.Create;
  for I := 1 to 10 do
    Ints.Push(I * I);
  WriteLn(Ints.Count, ' ', Ints.Pop, ' ', Ints.Peek);
  Names := TStack<string>.Create;
  Names.Push('alpha');
  Names.Push('beta');
  WriteLn(Names.Pop, ' ', Names.Pop, ' ', Names.Count);
  try
    Names.Pop;
  except
    on E: Exception do
      WriteLn('raised: ', E.Message);
  end;
  Pair := TPair<Integer, string>.Create(7, 'seven');
  Swapped := Pair.Swapped;
  WriteLn(Swapped.Key, ' ', Swapped.Value);
  Getter := TConstant<Double>.Create(2.5);
  WriteLn(Getter.Get:0:1);
  Words := TUtil.Twice<string>('echo');
  WriteLn(Length(Words), ' ', Words[0], ' ', Words[1]);
  Thing := TFactory<TThing>.Make;
  WriteLn(Thing.ClassName, ' ', TUtil.Made);
  WriteLn(SumOfSquares(4), ' ', Last<string>(Words));
  Thing.Free;
  Names.Free;
  Ints.Free;
end.

(* Libraries: LibraryGenerics *)
(* Output:
10 100 81
beta alpha 0
raised: empty stack
seven 7
2.5
2 echo echo
TThing 2
30 echo
*)
