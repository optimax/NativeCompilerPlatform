program GenericVirtual;
{ Generic virtual and interface methods (Native Pascal's extension, Native-Pascal-Dialect.md, section 3): a generic
  virtual method's instances called through an ancestor run the object's class's override for the same type arguments,
  an abstract one's and inherited calls included, in a generic class's instance too; a class lowered after an instance
  was named gets its override for it; a generic interface method's instances called through the interface run the
  implementing class's generic method, a static one through a thunk and a virtual one through the object's class, an
  ancestor's for a descendant, a class listing an interface descending from the method's, a generic class's instance,
  and a class lowered after the instance was named. }
type
  TShape = class
    procedure Describe<T>(const Item: T); virtual;
    function Tag<T>(const Item: T): T; virtual; abstract;
  end;

  TCircle = class(TShape)
    procedure Describe<T>(const Item: T); override;
    function Tag<T>(const Item: T): T; override;
  end;

  TRing = class(TCircle)
    procedure Describe<T>(const Item: T); override;
  end;

  TSquare = class(TShape)
    procedure Describe<T>(const Item: T); override;
  end;

  IConverter = interface
    function Convert<T>(const Item: T): T;
    function Name<T>: string;
  end;

  TConverter = class(TInterfacedObject, IConverter)
    function Convert<T>(const Item: T): T;
    function Name<T>: string; virtual;
  end;

  TLoudConverter = class(TConverter)
    function Name<T>: string; override;
  end;

  INamedConverter = interface(IConverter)
    function Title: string;
  end;

  TPrefixer<P> = class(TInterfacedObject, INamedConverter)
    Prefix: P;
    function Convert<T>(const Item: T): T;
    function Name<T>: string;
    function Title: string;
  end;

  TBox<T> = class
    Item: T;
    function Show<U>(const Extra: U): string; virtual;
  end;

  TLabelBox<T> = class(TBox<T>)
    function Show<U>(const Extra: U): string; override;
  end;

procedure TShape.Describe<T>(const Item: T);
begin
  WriteLn('shape ', SizeOf(T));
end;

procedure TCircle.Describe<T>(const Item: T);
begin
  Write('circle, ');
  inherited;
end;

function TCircle.Tag<T>(const Item: T): T;
begin
  Result := Item;
end;

procedure TRing.Describe<T>(const Item: T);
begin
  Write('ring, ');
  inherited Describe<T>(Item);
end;

procedure TSquare.Describe<T>(const Item: T);
begin
  WriteLn('square ', SizeOf(T));
end;

function TConverter.Convert<T>(const Item: T): T;
begin
  Result := Item;
end;

function TConverter.Name<T>: string;
begin
  Result := 'plain';
end;

function TLoudConverter.Name<T>: string;
begin
  Result := 'loud';
end;

function TPrefixer<P>.Convert<T>(const Item: T): T;
begin
  Result := Item;
end;

function TPrefixer<P>.Name<T>: string;
begin
  Result := 'prefixer ' + Title;
end;

function TPrefixer<P>.Title: string;
begin
  Result := 'titled';
end;

function MakePrefixer: IConverter;
var
  Named: INamedConverter;
begin
  // TPrefixer<Integer> is lowered here, after Convert<Integer> and Name<Byte> were named. Its class lists INamedConverter,
  // so it gives an IConverter through it, as Delphi takes it.
  Named := TPrefixer<Integer>.Create;
  Result := Named;
end;

function TBox<T>.Show<U>(const Extra: U): string;
begin
  Result := Item;
end;

function TLabelBox<T>.Show<U>(const Extra: U): string;
begin
  Result := 'label ' + inherited Show(Extra);
end;

procedure Late;
var
  Shape: TShape;
begin
  // TSquare is lowered here, after Describe<Integer> and Describe<Char> were named.
  Shape := TSquare.Create;
  Shape.Describe<Integer>(1);
  Shape.Describe('q');
  Shape.Free;
end;

var
  Shape: TShape;
  Converter: IConverter;
  Box: TBox<string>;
begin
  Shape := TRing.Create;
  Shape.Describe<Integer>(1);
  Shape.Describe('x');
  WriteLn(Shape.Tag<string>('tagged'), ' ', Shape.Tag(5));
  Shape.Free;
  Shape := TShape.Create;
  Shape.Describe<Double>(1.5);
  Shape.Free;
  Late;
  Converter := TLoudConverter.Create;
  WriteLn(Converter.Convert<Integer>(7), ' ', Converter.Convert('s'), ' ', Converter.Name<Byte>);
  Converter := TConverter.Create;
  WriteLn(Converter.Name<Integer>);
  Converter := MakePrefixer;
  WriteLn(Converter.Convert<Integer>(8), ' ', Converter.Name<Byte>);
  Converter := nil;
  Box := TLabelBox<string>.Create;
  Box.Item := 'boxed';
  WriteLn(Box.Show<Integer>(3));
  Box.Free;
end.
(* Output:
ring, circle, shape 4
ring, circle, shape 2
tagged 5
shape 8
square 4
square 2
7 s loud
plain
8 prefixer titled
label boxed
*)
