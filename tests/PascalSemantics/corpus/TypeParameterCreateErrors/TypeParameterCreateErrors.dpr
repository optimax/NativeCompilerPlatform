program TypeParameterCreateErrors;
{ T.Create of a type parameter, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: T.Create of a Type Parameter With the
  constructor Constraint Given Integer"): T.Create; and T.Create(); as a statement E2014 naming T, of the constructor
  constraint alone, beside class and beside a class; a constructor called on a type parameter without the constructor
  constraint (T: class, T: TFoo; Create and another constructor, in a statement and in an expression) E2568; of the
  constructor constraint alone, T has no member but Create (T.ClassName, a value's ClassName and Free, T.Create.Free
  E2003), where class and constructor give TObject's; T.Create of no constraint E2003. }

{$APPTYPE CONSOLE}

type
  TFoo = class
    constructor Create;
    constructor Make(N: Integer);
  end;

  TCtor<T: constructor> = class
    class procedure Statement;
    class procedure Called;
    class procedure Members;
    class function Made: T;
  end;

  TClassCtor<T: class, constructor> = class
    class procedure Statement;
    class procedure Members;
  end;

  TFooCtor<T: TFoo, constructor> = class
    class procedure Statement;
  end;

  TFooOnly<T: TFoo> = class
    class procedure Statement;
    class function Made: T;
    class function MadeOther: T;
  end;

  TClassOnly<T: class> = class
    class procedure Statement;
    class function Made: T;
    class procedure Freed;
  end;

  TNone<T> = class
    class function Made: T;
  end;

constructor TFoo.Create;
begin
end;

constructor TFoo.Make(N: Integer);
begin
end;

class procedure TCtor<T>.Statement;
begin
  T.Create;
end;

class procedure TCtor<T>.Called;
begin
  T.Create();
end;

class procedure TCtor<T>.Members;
var
  X: T;
  S: string;
begin
  S := T.ClassName;
  X := T.Create;
  S := X.ClassName;
  X.Free;
  T.Create.Free;
end;

class function TCtor<T>.Made: T;
begin
  Result := T.Create();
end;

class procedure TClassCtor<T>.Statement;
begin
  T.Create;
end;

class procedure TClassCtor<T>.Members;
var
  X: T;
  S: string;
begin
  S := T.ClassName;
  X := T.Create;
  S := X.ClassName;
  X.Free;
  T.Create.Free;
end;

class procedure TFooCtor<T>.Statement;
begin
  T.Create;
end;

class procedure TFooOnly<T>.Statement;
begin
  T.Create;
end;

class function TFooOnly<T>.Made: T;
begin
  Result := T.Create;
end;

class function TFooOnly<T>.MadeOther: T;
begin
  Result := T.Make(1);
end;

class procedure TClassOnly<T>.Statement;
begin
  T.Create;
end;

class function TClassOnly<T>.Made: T;
begin
  Result := T.Create;
end;

class procedure TClassOnly<T>.Freed;
var
  O: TObject;
begin
  O := T.Create;
  T.Create.Free;
  O.Free;
end;

class function TNone<T>.Made: T;
begin
  Result := T.Create;
end;

begin
end.
