program TypeInfoEntries;

{$APPTYPE CONSOLE}

{ Type information through the module's type entries (TO-DO-PAS "Native Pascal: Type Information Through the Module's Type
  Entries"; Documents/architecture/generics-v1-draft.md, sections 12.5 and 12.11, item 6): TypeInfo(T) and GetTypeKind(T) in
  a generic class's instances given each kind of type, the unit's, the program's and System's, the unit's types' information
  named directly, a class's ancestor's, a set's elements' and published properties' types' information, the same address
  whoever asks, and the types of the unit's implementation that its own code gives as type arguments. An enumeration of given
  values has no information: TypeInfo(T) nil, GetTypeKind(T) tkEnumeration, and the default comparer compares its values
  unsigned, as dcc64 37.0's programs compare them. Built against the unit's .nlib too, whose code writes its types' entries.
  dcc64 37.0's output. Written for these checks. }

uses
  System.SysUtils, System.TypInfo, System.Generics.Defaults, System.Generics.Collections, TypeInfoEntriesUnit;

type
  TLocal = (lA, lB);
  TLocalGiven = (lgNeg = -1, lgOne = 1, lgFive = 5);

procedure Show(const What: string; P: PTypeInfo);
begin
  if P = nil then
    WriteLn(What, ': nil')
  else
    WriteLn(What, ': ', string(P^.Name), ' ', Ord(P^.Kind));
end;

var
  Given: TList<TLocalGiven>;
  C: IComparer<TLocalGiven>;
begin
  WriteLn(TBox<TShade>.Describe);
  WriteLn(TBox<TGiven>.Describe);
  WriteLn(TBox<TCount>.Describe);
  WriteLn(TBox<TPoint>.Describe);
  WriteLn(TBox<TShades>.Describe);
  WriteLn(TBox<TAnimal>.Describe);
  WriteLn(TBox<TDog>.Describe);
  WriteLn(TBox<Integer>.Describe);
  WriteLn(TBox<string>.Describe);
  WriteLn(TBox<TLocal>.Describe);
  WriteLn(TBox<TLocalGiven>.Describe);
  WriteLn(DescribeHidden);
  Show('TShade', TypeInfo(TShade));
  Show('TCount', TypeInfo(TCount));
  Show('TPoint', TypeInfo(TPoint));
  Show('TAnimal', TypeInfo(TAnimal));
  Show('TDog parent', GetTypeData(TypeInfo(TDog))^.ParentInfo^);
  Show('TShades element', GetTypeData(TypeInfo(TShades))^.CompType^);
  Show('TAnimal.Name', GetPropInfo(TAnimal, 'Name')^.PropType^);
  Show('TAnimal.Shade', GetPropInfo(TAnimal, 'Shade')^.PropType^);
  WriteLn(TypeInfo(TShade) = TypeInfo(TShade), ' ', TypeInfo(TAnimal) = TAnimal.ClassInfo, ' ', TypeInfo(TDog) = TDog.ClassInfo);
  WriteLn(Ord(GetTypeKind(TGiven)), ' ', Ord(GetTypeKind(TLocalGiven)), ' ', Ord(GetTypeKind(TCount)), ' ', Ord(GetTypeKind(TDog)));
  WriteLn(GetEnumName(TypeInfo(TShade), Ord(Dark)), ' ', GetEnumName(TypeInfo(TLocal), Ord(lB)));
  C := TComparer<TLocalGiven>.Default;
  WriteLn(Ord(C.Compare(lgNeg, lgOne) > 0), ' ', Ord(C.Compare(lgOne, lgFive) > 0), ' ', Ord(C.Compare(lgFive, lgNeg) > 0));
  Given := TList<TLocalGiven>.Create;
  Given.Add(lgFive);
  Given.Add(lgNeg);
  Given.Add(lgOne);
  Given.Sort;
  WriteLn(Ord(Given[0]), ' ', Ord(Given[1]), ' ', Ord(Given[2]));
  Given.Free;
end.

(* Output:
TShade 3 3
nil 3
TCount 1 1
TPoint 14 14
TShades 6 6
TAnimal 7 7
TDog 7 7
Integer 1 1
string 18 18
TLocal 3 3
nil 3
THidden 3 3 / THiddenRec 14 14
TShade: TShade 3
TCount: TCount 1
TPoint: TPoint 14
TAnimal: TAnimal 7
TDog parent: TAnimal 7
TShades element: TShade 3
TAnimal.Name: string 18
TAnimal.Shade: TShade 3
TRUE TRUE TRUE
3 3 1 7
Dark lB
1 0 0
1 5 -1
*)

(* Libraries: TypeInfoEntriesUnit *)
