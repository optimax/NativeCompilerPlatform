program ListIndexErrors;
{ System.Generics.Collections' lists' index errors as Delphi 13's (TO-DO-PAS "Native Pascal: TList<T>'s Index Error as
  Delphi 13's"), as dcc64 37.0's: EArgumentOutOfRangeException with ListIndexErrorMsg's text, the list's class name
  (its type arguments qualified by their units) and its range ('List index out of bounds (4).  TList<System.Integer>
  range is 0..3', '... is empty'), with range checks on too; TCollection's items through it; Insert's range up to the
  count; Move of an index to itself checking nothing; DeleteRange, a negative Count and a negative Capacity 'Argument
  out of range'; a Capacity below the count deleting the items beyond it. TList<T>.Exchange's checks are the Dialect's
  section 2's, not tested here. }
{$R+}
uses
  System.SysUtils, System.Types, System.Classes, System.Generics.Collections;

type
  TFoo = class
    N: Integer;
    destructor Destroy; override;
  end;
  TRec = record
    A: Integer;
  end;
  TIntList = class(TList<Integer>);
  TBox<T> = class
  end;
  TWatch = class
    procedure Notified(Sender: TObject; const Item: Integer; Action: TCollectionNotification);
  end;

destructor TFoo.Destroy;
begin
  WriteLn('free ', N);
  inherited;
end;

procedure TWatch.Notified(Sender: TObject; const Item: Integer; Action: TCollectionNotification);
begin
  WriteLn('notify ', Item, ' ', Ord(Action));
end;

var
  L: TList<Integer>;

procedure Raises(const What: string; P: TProc);
var
  I: Integer;
begin
  L := TList<Integer>.Create;
  L.AddRange([10, 20, 30, 40]);
  try
    try
      P;
      Write(What, ': none [');
      for I in L do
        Write(I, ' ');
      WriteLn('] ', L.Count, ' ', L.Capacity);
    except
      on E: Exception do
        WriteLn(What, ': ', E.ClassName, ' ', E.Message);
    end;
  finally
    L.Free;
  end;
end;

procedure Show(const What: string; P: TProc);
begin
  try
    P;
    WriteLn(What, ': none');
  except
    on E: Exception do
      WriteLn(What, ': ', E.ClassName, ' ', E.Message);
  end;
end;

var
  X, I: Integer;
  W: TWatch;
  O: TObjectList<TFoo>;
  F: TFoo;
begin
  WriteLn('-- TList<Integer>');
  Raises('Items[4]', procedure begin X := L[4]; end);
  Raises('Items[-1]', procedure begin X := L[-1]; end);
  Raises('Items[9]:=', procedure begin L[9] := 1; end);
  Raises('Items[-1]:=', procedure begin L[-1] := 1; end);
  Raises('Empty Items[0]', procedure begin L.Clear; X := L[0]; end);
  Raises('Insert(5)', procedure begin L.Insert(5, 1); end);
  Raises('Insert(4)', procedure begin L.Insert(4, 1); end);
  Raises('Insert(-1)', procedure begin L.Insert(-1, 1); end);
  Raises('InsertRange(5)', procedure begin L.InsertRange(5, [1, 2]); end);
  Raises('InsertRange(-1)', procedure begin L.InsertRange(-1, [1, 2]); end);
  Raises('Delete(4)', procedure begin L.Delete(4); end);
  Raises('Delete(-1)', procedure begin L.Delete(-1); end);
  Raises('Empty Delete(0)', procedure begin L.Clear; L.Delete(0); end);
  Raises('ExtractAt(4)', procedure begin L.ExtractAt(4); end);
  Raises('ExtractAt(-1)', procedure begin L.ExtractAt(-1); end);
  Raises('DeleteRange(-1,1)', procedure begin L.DeleteRange(-1, 1); end);
  Raises('DeleteRange(1,-1)', procedure begin L.DeleteRange(1, -1); end);
  Raises('DeleteRange(2,3)', procedure begin L.DeleteRange(2, 3); end);
  Raises('DeleteRange(4,0)', procedure begin L.DeleteRange(4, 0); end);
  Raises('DeleteRange(5,0)', procedure begin L.DeleteRange(5, 0); end);
  Raises('Move(0,4)', procedure begin L.Move(0, 4); end);
  Raises('Move(4,0)', procedure begin L.Move(4, 0); end);
  Raises('Move(-1,0)', procedure begin L.Move(-1, 0); end);
  Raises('Move(5,6)', procedure begin L.Move(5, 6); end);
  Raises('Move(6,5)', procedure begin L.Move(6, 5); end);
  Raises('Move(1,1)', procedure begin L.Move(1, 1); end);
  Raises('Move(5,5)', procedure begin L.Move(5, 5); end);
  Raises('Move(-1,-1)', procedure begin L.Move(-1, -1); end);
  Raises('Count:=-1', procedure begin L.Count := -1; end);
  Raises('Count:=6', procedure begin L.Count := 6; end);
  Raises('Capacity:=2', procedure begin L.Capacity := 2; end);
  Raises('Capacity:=-1', procedure begin L.Capacity := -1; end);
  Raises('Empty First', procedure begin L.Clear; X := L.First; end);
  Raises('Empty Last', procedure begin L.Clear; X := L.Last; end);

  WriteLn('-- other lists');
  Show('TList<string>', procedure var S: TList<string>; begin S := TList<string>.Create;
    try WriteLn(S[0]); finally S.Free; end; end);
  Show('TList<TFoo>', procedure var S: TList<TFoo>; begin S := TList<TFoo>.Create;
    try S.Add(nil); S[1] := nil; finally S.Free; end; end);
  Show('TList<TRec>', procedure var S: TList<TRec>; R: TRec; begin S := TList<TRec>.Create;
    try R := S[2]; WriteLn(R.A); finally S.Free; end; end);
  Show('TList<TBox<Integer>>', procedure var S: TList<TBox<Integer>>; begin S := TList<TBox<Integer>>.Create;
    try S.Delete(0); finally S.Free; end; end);
  Show('TObjectList<TFoo>', procedure var S: TObjectList<TFoo>; begin S := TObjectList<TFoo>.Create;
    try S.Delete(3); finally S.Free; end; end);
  Show('TIntList', procedure var S: TIntList; begin S := TIntList.Create;
    try S.Add(1); X := S[1]; finally S.Free; end; end);
  Show('TList<Double>', procedure var S: TList<Double>; begin S := TList<Double>.Create;
    try S.Insert(1, 1); finally S.Free; end; end);
  Show('TList<TPoint>', procedure var S: TList<TPoint>; begin S := TList<TPoint>.Create;
    try S.Delete(1); finally S.Free; end; end);
  Show('TList<Char>', procedure var S: TList<Char>; begin S := TList<Char>.Create;
    try S.Move(1, 2); finally S.Free; end; end);
  Show('TList<TObject>', procedure var S: TList<TObject>; begin S := TList<TObject>.Create;
    try S.DeleteRange(1, 2); finally S.Free; end; end);
  Show('TStack Pop', procedure var S: TStack<Integer>; begin S := TStack<Integer>.Create;
    try S.Pop; finally S.Free; end; end);
  Show('TQueue Dequeue', procedure var S: TQueue<Integer>; begin S := TQueue<Integer>.Create;
    try S.Dequeue; finally S.Free; end; end);

  WriteLn('-- TCollection');
  Show('Items[5]', procedure var C: TCollection; begin C := TCollection.Create(TCollectionItem);
    try C.Add; C.Add; WriteLn(C.Items[5].ID); finally C.Free; end; end);
  Show('Items[-1]', procedure var C: TCollection; begin C := TCollection.Create(TCollectionItem);
    try C.Add; WriteLn(C.Items[-1].ID); finally C.Free; end; end);
  Show('Delete(3)', procedure var C: TCollection; begin C := TCollection.Create(TCollectionItem);
    try C.Add; C.Delete(3); finally C.Free; end; end);
  Show('Insert(3)', procedure var C: TCollection; begin C := TCollection.Create(TCollectionItem);
    try C.Add; C.Insert(3); finally C.Free; end; end);
  Show('Items[2]:=', procedure var C: TCollection; begin C := TCollection.Create(TCollectionItem);
    try C.Add; C.Items[2] := nil; finally C.Free; end; end);
  Show('Empty Items[0]', procedure var C: TCollection; begin C := TCollection.Create(TCollectionItem);
    try WriteLn(C.Items[0].ID); finally C.Free; end; end);

  WriteLn('-- a capacity below the count');
  W := TWatch.Create;
  L := TList<Integer>.Create;
  L.AddRange([10, 20, 30, 40]);
  L.OnNotify := W.Notified;
  L.Capacity := 2;
  WriteLn('capacity 2: ', L.Count, ' ', L.Capacity, ' ', L[1]);
  L.Capacity := 0;
  WriteLn('capacity 0: ', L.Count, ' ', L.Capacity);
  L.OnNotify := nil;
  L.Free;
  W.Free;
  O := TObjectList<TFoo>.Create;
  for I := 1 to 4 do
  begin
    F := TFoo.Create;
    F.N := I;
    O.Add(F);
  end;
  O.Capacity := 1;
  WriteLn('objects: ', O.Count, ' ', O.Capacity);
  O.Free;
end.
(* Output:
-- TList<Integer>
Items[4]: EArgumentOutOfRangeException List index out of bounds (4).  TList<System.Integer> range is 0..3
Items[-1]: EArgumentOutOfRangeException List index out of bounds (-1).  TList<System.Integer> range is 0..3
Items[9]:=: EArgumentOutOfRangeException List index out of bounds (9).  TList<System.Integer> range is 0..3
Items[-1]:=: EArgumentOutOfRangeException List index out of bounds (-1).  TList<System.Integer> range is 0..3
Empty Items[0]: EArgumentOutOfRangeException List index out of bounds (0).  TList<System.Integer> is empty
Insert(5): EArgumentOutOfRangeException List index out of bounds (5).  TList<System.Integer> range is 0..4
Insert(4): none [10 20 30 40 1 ] 5 8
Insert(-1): EArgumentOutOfRangeException List index out of bounds (-1).  TList<System.Integer> range is 0..4
InsertRange(5): EArgumentOutOfRangeException List index out of bounds (5).  TList<System.Integer> range is 0..4
InsertRange(-1): EArgumentOutOfRangeException List index out of bounds (-1).  TList<System.Integer> range is 0..4
Delete(4): EArgumentOutOfRangeException List index out of bounds (4).  TList<System.Integer> range is 0..3
Delete(-1): EArgumentOutOfRangeException List index out of bounds (-1).  TList<System.Integer> range is 0..3
Empty Delete(0): EArgumentOutOfRangeException List index out of bounds (0).  TList<System.Integer> is empty
ExtractAt(4): EArgumentOutOfRangeException List index out of bounds (4).  TList<System.Integer> range is 0..3
ExtractAt(-1): EArgumentOutOfRangeException List index out of bounds (-1).  TList<System.Integer> range is 0..3
DeleteRange(-1,1): EArgumentOutOfRangeException Argument out of range
DeleteRange(1,-1): EArgumentOutOfRangeException Argument out of range
DeleteRange(2,3): EArgumentOutOfRangeException Argument out of range
DeleteRange(4,0): none [10 20 30 40 ] 4 4
DeleteRange(5,0): EArgumentOutOfRangeException Argument out of range
Move(0,4): EArgumentOutOfRangeException List index out of bounds (4).  TList<System.Integer> range is 0..3
Move(4,0): EArgumentOutOfRangeException List index out of bounds (4).  TList<System.Integer> range is 0..3
Move(-1,0): EArgumentOutOfRangeException List index out of bounds (-1).  TList<System.Integer> range is 0..3
Move(5,6): EArgumentOutOfRangeException List index out of bounds (5).  TList<System.Integer> range is 0..3
Move(6,5): EArgumentOutOfRangeException List index out of bounds (6).  TList<System.Integer> range is 0..3
Move(1,1): none [10 20 30 40 ] 4 4
Move(5,5): none [10 20 30 40 ] 4 4
Move(-1,-1): none [10 20 30 40 ] 4 4
Count:=-1: EArgumentOutOfRangeException Argument out of range
Count:=6: none [10 20 30 40 0 0 ] 6 6
Capacity:=2: none [10 20 ] 2 2
Capacity:=-1: EArgumentOutOfRangeException Argument out of range
Empty First: EArgumentOutOfRangeException List index out of bounds (0).  TList<System.Integer> is empty
Empty Last: EArgumentOutOfRangeException List index out of bounds (-1).  TList<System.Integer> is empty
-- other lists
TList<string>: EArgumentOutOfRangeException List index out of bounds (0).  TList<System.string> is empty
TList<TFoo>: EArgumentOutOfRangeException List index out of bounds (1).  TList<ListIndexErrors.TFoo> range is 0..0
TList<TRec>: EArgumentOutOfRangeException List index out of bounds (2).  TList<ListIndexErrors.TRec> is empty
TList<TBox<Integer>>: EArgumentOutOfRangeException List index out of bounds (0).  TList<ListIndexErrors.TBox<System.Integer>> is empty
TObjectList<TFoo>: EArgumentOutOfRangeException List index out of bounds (3).  TObjectList<ListIndexErrors.TFoo> is empty
TIntList: EArgumentOutOfRangeException List index out of bounds (1).  TIntList range is 0..0
TList<Double>: EArgumentOutOfRangeException List index out of bounds (1).  TList<System.Double> range is 0..0
TList<TPoint>: EArgumentOutOfRangeException List index out of bounds (1).  TList<System.Types.TPoint> is empty
TList<Char>: EArgumentOutOfRangeException List index out of bounds (1).  TList<System.Char> is empty
TList<TObject>: EArgumentOutOfRangeException Argument out of range
TStack Pop: EListError Unbalanced stack or queue operation
TQueue Dequeue: EListError Unbalanced stack or queue operation
-- TCollection
Items[5]: EArgumentOutOfRangeException List index out of bounds (5).  TList<System.Classes.TCollectionItem> range is 0..1
Items[-1]: EArgumentOutOfRangeException List index out of bounds (-1).  TList<System.Classes.TCollectionItem> range is 0..0
Delete(3): EArgumentOutOfRangeException List index out of bounds (3).  TList<System.Classes.TCollectionItem> range is 0..0
Insert(3): EArgumentOutOfRangeException List index out of bounds (3).  TList<System.Classes.TCollectionItem> range is 0..1
Items[2]:=: EArgumentOutOfRangeException List index out of bounds (2).  TList<System.Classes.TCollectionItem> range is 0..0
Empty Items[0]: EArgumentOutOfRangeException List index out of bounds (0).  TList<System.Classes.TCollectionItem> is empty
-- a capacity below the count
notify 30 5
notify 40 5
capacity 2: 2 2 20
notify 10 5
notify 20 5
capacity 0: 0 0
free 2
free 3
free 4
objects: 1 1
free 1
*)
