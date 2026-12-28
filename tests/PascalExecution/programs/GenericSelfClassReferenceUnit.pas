unit GenericSelfClassReferenceUnit;
{ GenericSelfClassReference's unit: a generic class with a field of its type parameter whose class methods give Self to a
  TClass, as a parameter, a variable and a result. }

interface

type
  TCell<T> = class
    FItem: T;
    class function Named: string;
    class procedure Show;
    class function Back: TClass; virtual;
  end;

procedure Tell(const Tag: string; C: TClass);

implementation

procedure Tell(const Tag: string; C: TClass);
begin
  WriteLn(Tag, ' ', C.ClassName, ' ', C.ClassParent.ClassName, ' ', C.InstanceSize > SizeOf(Pointer));
end;

class function TCell<T>.Named: string;
var
  C: TClass;
begin
  C := Self;
  Result := C.ClassName;
end;

class procedure TCell<T>.Show;
begin
  Tell('cell', Self);
  Tell('back', Back);
end;

class function TCell<T>.Back: TClass;
begin
  Result := Self;
end;

end.
