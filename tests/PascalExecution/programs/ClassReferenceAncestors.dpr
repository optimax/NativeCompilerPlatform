program ClassReferenceAncestors;

{$APPTYPE CONSOLE}

{ A class reference type's value converted to a class reference type of an ancestor, as dcc64 37.0 converts it (TO-DO-PAS
  "Native Pascal: A Class Reference of a Descendant's Class Reference Type"): a class reference type declared before its
  class in its type section, as Vcl.ComCtrls declares TListColumnClass before TListColumn, the section's class before one
  of its name in another unit; a value of it given to TItems' constructor by inherited Create(GetColumnClass), a virtual
  method's result, as TListColumns gives one to TCollection's; assigned, passed by value and const, in open and dynamic
  arrays, returned, written to a property, in typed constants and initialized variables; a class's name as a value of
  class of the class; the overloads of TClass, class of TBase and class of TChild chosen, beside Pointer and TObject,
  TClass before Pointer for a class twelve levels down; compared with = and <>; class reference types of another unit;
  a typecast to a descendant's class reference type. The output is dcc64's. }

uses
  ClassReferenceAncestorsShapes;

type
  TColumnClass = class of TColumn;

  TColumn = class(TItem)
    class function Kind: string; override;
  end;

  TWideColumn = class(TColumn)
    class function Kind: string; override;
  end;

  TColumns = class(TItems)
  protected
    function GetColumnClass: TColumnClass; virtual;
  public
    constructor Create;
  end;

  TWideColumns = class(TColumns)
  protected
    function GetColumnClass: TColumnClass; override;
  end;

  TCircleRef = class of TCircle;

  TCircle = class(TShape)
    class function Kind: string; override;
  end;

  TBase = class
    class function Name: string; virtual;
  end;

  TChild = class(TBase)
    class function Name: string; override;
  end;

  TGrand = class(TChild)
    class function Name: string; override;
  end;

  TBaseClass = class of TBase;
  TChildClass = class of TChild;
  TGrandClass = class of TGrand;

  TDeep2 = class(TGrand) end;
  TDeep3 = class(TDeep2) end;
  TDeep4 = class(TDeep3) end;
  TDeep5 = class(TDeep4) end;
  TDeep6 = class(TDeep5) end;
  TDeep7 = class(TDeep6) end;
  TDeep8 = class(TDeep7) end;
  TDeep9 = class(TDeep8) end;
  TDeep10 = class(TDeep9) end;
  TDeep11 = class(TDeep10) end;
  TDeep11Class = class of TDeep11;

  THolder = class
  private
    FItem: TBaseClass;
  public
    property Item: TBaseClass read FItem write FItem;
  end;

class function TColumn.Kind: string;
begin
  Result := 'column';
end;

class function TWideColumn.Kind: string;
begin
  Result := 'wide column';
end;

function TColumns.GetColumnClass: TColumnClass;
begin
  Result := TColumn;
end;

constructor TColumns.Create;
begin
  inherited Create(GetColumnClass);
end;

function TWideColumns.GetColumnClass: TColumnClass;
begin
  Result := TWideColumn;
end;

class function TCircle.Kind: string;
begin
  Result := 'local circle';
end;

class function TBase.Name: string;
begin
  Result := 'base';
end;

class function TChild.Name: string;
begin
  Result := 'child';
end;

class function TGrand.Name: string;
begin
  Result := 'grand';
end;

procedure TakeBase(B: TBaseClass);
begin
  Writeln('TakeBase ', B.ClassName, ' ', B.Name);
end;

procedure TakeConst(const B: TBaseClass);
begin
  Writeln('TakeConst ', B.ClassName, ' ', B.Name);
end;

procedure TakeClass(C: TClass);
begin
  Writeln('TakeClass ', C.ClassName);
end;

procedure TakeOpen(const A: array of TBaseClass);
var
  I: Integer;
begin
  for I := Low(A) to High(A) do
    Writeln('TakeOpen ', I, ' ', A[I].ClassName, ' ', A[I].Name);
end;

function ChildOf: TChildClass;
begin
  Result := TChild;
end;

function GrandOf: TGrandClass;
begin
  Result := TGrand;
end;

function AsBase(C: TChildClass): TBaseClass;
begin
  Result := C;
end;

function AsClass(G: TGrandClass): TClass;
begin
  Exit(G);
end;

procedure Over(C: TClass); overload;
begin
  Writeln('Over TClass ', C.ClassName);
end;

procedure Over(B: TBaseClass); overload;
begin
  Writeln('Over TBaseClass ', B.ClassName);
end;

procedure Over(C: TChildClass); overload;
begin
  Writeln('Over TChildClass ', C.ClassName);
end;

procedure Two(C: TClass); overload;
begin
  Writeln('Two TClass ', C.ClassName);
end;

procedure Two(B: TBaseClass); overload;
begin
  Writeln('Two TBaseClass ', B.ClassName);
end;

procedure Far(C: TClass); overload;
begin
  Writeln('Far TClass ', C.ClassName);
end;

procedure Far(G: TGrandClass); overload;
begin
  Writeln('Far TGrandClass ', G.ClassName);
end;

procedure Ptr(P: Pointer); overload;
begin
  Writeln('Ptr Pointer');
end;

procedure Ptr(B: TBaseClass); overload;
begin
  Writeln('Ptr TBaseClass ', B.ClassName);
end;

procedure Obj(O: TObject); overload;
begin
  Writeln('Obj TObject');
end;

procedure Obj(C: TClass); overload;
begin
  Writeln('Obj TClass ', C.ClassName);
end;

procedure Deep(P: Pointer); overload;
begin
  Writeln('Deep Pointer');
end;

procedure Deep(C: TClass); overload;
begin
  Writeln('Deep TClass ', C.ClassName);
end;

const
  Typed: TBaseClass = TChild;
  Classes: array[0..1] of TBaseClass = (TChild, TGrand);

var
  Initialized: TClass = TGrand;
  B: TBaseClass;
  C: TChildClass;
  G: TGrandClass;
  K: TClass;
  DeepRef: TDeep11Class;
  P: Pointer;
  Columns: TColumns;
  H: THolder;
  A: array[0..1] of TBaseClass;
  D: array of TBaseClass;
  R: TCircleRef;
  S: TShapeClass;
  CC: TCircleClass;
begin
  Columns := TColumns.Create;
  Writeln('ItemClass ', Columns.ItemClass.ClassName, ' ', Columns.ItemClass.Kind);
  Columns.Free;
  Columns := TWideColumns.Create;
  Writeln('ItemClass ', Columns.ItemClass.ClassName, ' ', Columns.ItemClass.Kind);
  Columns.Free;
  R := TCircle;
  S := R;
  Writeln('R ', R.ClassName, ' ', R.Kind, ' ', S.Kind, ' ', R.InheritsFrom(ClassReferenceAncestorsShapes.TCircle));

  C := TChild;
  G := TGrand;
  B := C;
  Writeln('B := C ', B.ClassName, ' ', B.Name);
  B := G;
  Writeln('B := G ', B.ClassName, ' ', B.Name);
  K := C;
  Writeln('K := C ', K.ClassName);
  K := G;
  Writeln('K := G ', K.ClassName);
  C := G;
  Writeln('C := G ', C.ClassName, ' ', C.Name);
  B := TGrand;
  Writeln('B := TGrand ', B.ClassName, ' ', B.Name);
  C := TChild;
  TakeBase(C);
  TakeBase(G);
  TakeBase(ChildOf);
  TakeBase(GrandOf());
  TakeBase(TGrand);
  TakeConst(G);
  TakeClass(C);
  TakeClass(GrandOf);
  TakeOpen([C, G, ChildOf, TBase]);
  Writeln('AsBase ', AsBase(G).ClassName, ' ', AsBase(G).Name);
  Writeln('AsClass ', AsClass(G).ClassName);
  H := THolder.Create;
  H.Item := G;
  Writeln('Item ', H.Item.ClassName, ' ', H.Item.Name);
  H.Item := TChild;
  Writeln('Item ', H.Item.ClassName, ' ', H.Item.Name);
  H.Free;
  A[0] := C;
  A[1] := G;
  Writeln('A ', A[0].ClassName, ' ', A[1].ClassName);
  D := [G, C, TBase];
  Writeln('D ', Length(D), ' ', D[0].ClassName, ' ', D[1].Name, ' ', D[2].Name);
  Writeln('Typed ', Typed.ClassName, ' ', Typed.Name, ' ', Classes[0].Name, ' ', Classes[1].Name, ' ', Initialized.ClassName);

  Over(C);
  Over(G);
  Over(B);
  Over(K);
  Over(TBase);
  Over(TChild);
  Over(TGrand);
  Over(TObject);
  Two(C);
  Two(TChild);
  Two(TObject);
  Far(TChild);
  Far(TGrand);
  Far(G);
  C := TGrand;
  Far(C);
  Ptr(C);
  Ptr(TChild);
  Obj(TChild);
  Deep(TDeep11);
  DeepRef := TDeep11;
  Deep(DeepRef);

  B := TChild;
  C := TChild;
  P := C;
  Writeln('B = C ', B = C, ' C = B ', C = B, ' B <> G ', B <> G, ' G <> B ', G <> B);
  K := C;
  Writeln('K = C ', K = C, ' C = K ', C = K, ' G = C ', G = C);
  Writeln('B = TChild ', B = TChild, ' C = TBase ', C = TBase, ' TBase = C ', TBase = C, ' C <> TGrand ', C <> TGrand);
  Writeln('C = P ', C = P, ' P = C ', P = C, ' P = TChild ', P = TChild, ' TChild = nil ', TChild = nil, ' C <> nil ', C <> nil);
  B := TBase;
  Writeln('InheritsFrom ', G.InheritsFrom(B), ' ', B.InheritsFrom(G));

  CC := ClassReferenceAncestorsShapes.TCircle;
  S := CC;
  Writeln('S := CC ', S.ClassName, ' ', S.Kind);
  Describe(CC);
  Describe(ClassReferenceAncestorsShapes.TCircle);
  B := TChild;
  C := TChildClass(B);
  Writeln('TChildClass(B) ', C.ClassName, ' ', C.Name);
end.

(* Output:
TItems.Create TColumn column
ItemClass TColumn column
TItems.Create TWideColumn wide column
ItemClass TWideColumn wide column
R TCircle local circle local circle FALSE
B := C TChild child
B := G TGrand grand
K := C TChild
K := G TGrand
C := G TGrand grand
B := TGrand TGrand grand
TakeBase TChild child
TakeBase TGrand grand
TakeBase TChild child
TakeBase TGrand grand
TakeBase TGrand grand
TakeConst TGrand grand
TakeClass TChild
TakeClass TGrand
TakeOpen 0 TChild child
TakeOpen 1 TGrand grand
TakeOpen 2 TChild child
TakeOpen 3 TBase base
AsBase TGrand grand
AsClass TGrand
Item TGrand grand
Item TChild child
A TChild TGrand
D 3 TGrand child base
Typed TChild child child grand TGrand
Over TChildClass TChild
Over TChildClass TGrand
Over TBaseClass TGrand
Over TClass TGrand
Over TBaseClass TBase
Over TChildClass TChild
Over TChildClass TGrand
Over TClass TObject
Two TBaseClass TChild
Two TBaseClass TChild
Two TClass TObject
Far TClass TChild
Far TGrandClass TGrand
Far TGrandClass TGrand
Far TClass TGrand
Ptr TBaseClass TGrand
Ptr TBaseClass TChild
Obj TClass TChild
Deep TClass TDeep11
Deep TClass TDeep11
B = C TRUE C = B TRUE B <> G TRUE G <> B TRUE
K = C TRUE C = K TRUE G = C FALSE
B = TChild TRUE C = TBase FALSE TBase = C FALSE C <> TGrand TRUE
C = P TRUE P = C TRUE P = TChild TRUE TChild = nil FALSE C <> nil TRUE
InheritsFrom TRUE FALSE
S := CC TCircle circle
Describe TCircle circle
Describe TCircle circle
TChildClass(B) TChild child
*)

(* Libraries: ClassReferenceAncestorsShapes *)
