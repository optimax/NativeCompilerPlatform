program BareNames;
{ A type's name without type arguments where a unit later in the uses clause declares a generic type of the name (TO-DO-PAS
  "Native Pascal: A Type's Name Without Type Arguments Past Generic Types of the Name"): System.Classes' TList past
  System.Generics.Collections' TList<T>, and BareNamesPlain's TBox past BareNamesGeneric's TBox<T>, in a variable's and a
  field's type, a constructor's call, a typecast, is and as, a class's name as a value, and an ancestor; BareNamesBefore,
  with the generic unit first, the same; the generic types still found with their type arguments. }
{$APPTYPE CONSOLE}

uses
  System.Classes, System.SysUtils, System.Generics.Collections, BareNamesPlain, BareNamesGeneric, BareNamesBefore;

type
  THolder = class
  public
    List: TList;
    Box: TBox;
  end;

  TOwnList = class(TList)
  public
    function Doubled: Integer;
  end;

function TOwnList.Doubled: Integer;
begin
  Result := Count * 2;
end;

var
  Holder: THolder;
  Other: TList;
  Own: TOwnList;
  Obj: TObject;
  Numbers: TList<Integer>;
  Generic: TBox<Integer>;
  Before: TBox;
  Kind: TClass;
begin
  Holder := THolder.Create;
  Holder.List := TList.Create;
  Holder.List.Add(Holder);
  Holder.List.Add(nil);
  Other := TList.Create;
  Other.Assign(Holder.List);
  WriteLn(Other.Count, ' ', Other.IndexOf(Holder), ' ', Other.ClassName, ' ', TList.ClassName);
  Obj := Other;
  WriteLn(Obj is TList, ' ', TList(Obj).Count, ' ', (Obj as TList).Last = nil);
  Own := TOwnList.Create;
  Own.Assign(Other);
  WriteLn(Own.Doubled, ' ', Own is TList, ' ', Own.ClassParent.ClassName);

  Holder.Box := TBox.Create(3);
  Obj := TBigBox.Create(4);
  WriteLn(Holder.Box.Describe, ', ', TBox(Obj).Describe, ', ', Obj is TBox, ', ', (Obj as TBox).Value);
  Kind := TBox;
  WriteLn(Kind.ClassName, ' ', TBox.ClassName, ' ', TBigBox.ClassParent.ClassName);

  Numbers := TList<Integer>.Create;
  Numbers.Add(5);
  Generic := TBox<Integer>.Create(6);
  WriteLn(Numbers.Count, ' ', Numbers[0], ' ', Generic.Describe, ' ', Generic.Item);

  Before := MakeBefore;
  WriteLn(Before.Describe, ', ', GenericBefore);

  Before.Free;
  Generic.Free;
  Numbers.Free;
  Obj.Free;
  Holder.Box.Free;
  Own.Free;
  Other.Free;
  Holder.List.Free;
  Holder.Free;
end.

(* Output:
2 0 TList TList
TRUE 2 TRUE
4 TRUE TList
box 3, big box 4, TRUE, 4
TBox TBox TBox
1 5 generic box 6
box 7, generic box x
*)
