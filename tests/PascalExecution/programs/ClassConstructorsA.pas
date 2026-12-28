unit ClassConstructorsA;
{ ClassConstructors' first unit (TO-DO-PAS "Native Pascal: Class Constructors and Class Destructors"): two classes, a record
  and a generic class with a class constructor and a class destructor each, run before the initialization section and
  after the finalization section, in the order declared and the reverse; a generic class's instance's with the first unit
  that names the instance; TUnused, which nothing uses, never. }

interface

type
  TFirst = class
  public
    class var Count: Integer;
    class constructor Create;
    class destructor Destroy;
  end;

  TSecond = class
    class constructor Create;
    class destructor Destroy;
  end;

  TCounter = record
    class var Value: Integer;
    class constructor Create;
    class destructor Destroy;
  end;

  TSized<T> = class
    class var Size: Integer;
    class constructor Create;
    class destructor Destroy;
  end;

  TUnused = class
    class constructor Create;
    class destructor Destroy;
  end;

implementation

class constructor TFirst.Create;
begin
  Count := 10;
  WriteLn('TFirst''s class constructor');
end;

class destructor TFirst.Destroy;
begin
  WriteLn('TFirst''s class destructor, Count ', Count);
end;

class constructor TSecond.Create;
begin
  WriteLn('TSecond''s class constructor');
end;

class destructor TSecond.Destroy;
begin
  WriteLn('TSecond''s class destructor');
end;

class constructor TCounter.Create;
begin
  Value := 5;
  WriteLn('TCounter''s class constructor');
end;

class destructor TCounter.Destroy;
begin
  WriteLn('TCounter''s class destructor');
end;

class constructor TSized<T>.Create;
begin
  Size := SizeOf(T);
  WriteLn('TSized''s class constructor, Size ', SizeOf(T));
end;

class destructor TSized<T>.Destroy;
begin
  WriteLn('TSized''s class destructor, Size ', Size);
end;

class constructor TUnused.Create;
begin
  WriteLn('TUnused''s class constructor');
end;

class destructor TUnused.Destroy;
begin
  WriteLn('TUnused''s class destructor');
end;

initialization
  WriteLn('ClassConstructorsA initialized: ', TFirst.Count, ' ', TCounter.Value);
finalization
  WriteLn('ClassConstructorsA finalized');
end.
