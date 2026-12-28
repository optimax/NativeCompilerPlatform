unit GenericClassTemplateStep2LeftUnit;
{ Helper unit for GenericClassTemplateStep2Left: generic classes and records with class constructors started from
  template bodies across unit boundaries in dcc64 37.0's BFS order. }

interface

type
  TPlain<T> = class
  public
    class var FUsed: Integer;
    Value: T;
    class constructor Create;
    constructor Create(const AValue: T);
  end;

  TRecordStep<T> = record
  public
    class var FStarts: Integer;
    Item: T;
    class constructor Create;
    class procedure Ping; static;
  end;

  TOwner<T> = class
  public
    FA: TPlain<T>;
    constructor Create(const AValue: T);
    destructor Destroy; override;
    function Touch: Integer;
  end;

  TTrigger = class
    class procedure Inner<T>; static;
    class procedure Outer<T>; static;
  end;

implementation

class constructor TPlain<T>.Create;
begin
  FUsed := 100 + SizeOf(T);
  WriteLn('TPlain start ', SizeOf(T));
end;

constructor TPlain<T>.Create(const AValue: T);
begin
  inherited Create;
  Value := AValue;
  Inc(FUsed);
end;

class constructor TRecordStep<T>.Create;
begin
  FStarts := SizeOf(T);
  WriteLn('TRecordStep start ', SizeOf(T));
end;

class procedure TRecordStep<T>.Ping;
begin
  Inc(FStarts);
end;

constructor TOwner<T>.Create(const AValue: T);
begin
  inherited Create;
  FA := TPlain<T>.Create(AValue);
end;

destructor TOwner<T>.Destroy;
begin
  FA.Free;
  inherited Destroy;
end;

function TOwner<T>.Touch: Integer;
begin
  Inc(TPlain<T>.FUsed, 10);
  Result := TPlain<T>.FUsed;
end;

class procedure TTrigger.Inner<T>;
begin
  TRecordStep<T>.Ping;
end;

class procedure TTrigger.Outer<T>;
begin
  Inc(TPlain<T>.FUsed);
  Inner<T>;
end;

end.
