unit ClassReferenceAncestorsShapes;
{ Class references for ClassReferenceAncestors from another unit: a collection that takes the class of its items, as
  System.Classes' TCollection takes a TCollectionItemClass, and shapes whose class reference types the program converts. }

interface

type
  TItem = class
    class function Kind: string; virtual;
  end;

  TItemClass = class of TItem;

  TItems = class
  private
    FItemClass: TItemClass;
  public
    constructor Create(AItemClass: TItemClass);
    property ItemClass: TItemClass read FItemClass;
  end;

  TShape = class
    class function Kind: string; virtual;
  end;

  TShapeClass = class of TShape;

  TCircle = class(TShape)
    class function Kind: string; override;
  end;

  TCircleClass = class of TCircle;

procedure Describe(S: TShapeClass);

implementation

class function TItem.Kind: string;
begin
  Result := 'item';
end;

constructor TItems.Create(AItemClass: TItemClass);
begin
  FItemClass := AItemClass;
  Writeln('TItems.Create ', AItemClass.ClassName, ' ', AItemClass.Kind);
end;

class function TShape.Kind: string;
begin
  Result := 'shape';
end;

class function TCircle.Kind: string;
begin
  Result := 'circle';
end;

procedure Describe(S: TShapeClass);
begin
  Writeln('Describe ', S.ClassName, ' ', S.Kind);
end;

end.
