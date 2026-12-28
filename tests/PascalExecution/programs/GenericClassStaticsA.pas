unit GenericClassStaticsA;
{ GenericClassTemplateStatics' generic classes (TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 2: Class
  Variables and Class Constructors"): TCounter<T>, whose class variables (a count, the last value of its type parameter
  and a string) are each instance's own, its class constructor and class destructor writing its instance's class name
  and count; TPlain<T>, a class variable and no class constructor; THolder<T>, whose methods hold both at its type
  parameter. Its unit names TCounter<Byte> and TCounter<string>, which its initialization starts. }

interface

type
  TCounter<T> = class
  private
    FItem: T;
    class var FCount: Integer;
    class var FLast: T;
    class var FName: string;
  public
    class constructor Make;
    class destructor Unmake;
    constructor Create(const AItem: T);
    procedure Bump;
    class procedure Hit(const X: T);
    class function Count: Integer;
    class function Last: T; static;
    class function Named: string; static;
    class property Total: Integer read FCount write FCount;
    property Item: T read FItem;
  end;

  TPlain<T> = class
  private
    class var FUsed: Integer;
  public
    class procedure Touch; static;
    class function Used: Integer; static;
  end;

  THolder<T> = class
  public
    class function Plain: Integer; static;
    class function Counted(const X: T): Integer; static;
  end;

procedure UnitUses;

implementation

uses
  System.SysUtils;

class constructor TCounter<T>.Make;
begin
  FName := 'n' + IntToStr(Length(TCounter<T>.ClassName));
  WriteLn('start ', TCounter<T>.ClassName, ' ', FCount);
end;

class destructor TCounter<T>.Unmake;
begin
  WriteLn('end ', TCounter<T>.ClassName, ' ', FCount, ' ', FName);
end;

constructor TCounter<T>.Create(const AItem: T);
begin
  inherited Create;
  FItem := AItem;
  Inc(FCount, 100);
end;

procedure TCounter<T>.Bump;
begin
  Inc(FCount, 10);
  FLast := FItem;
end;

class procedure TCounter<T>.Hit(const X: T);
begin
  Inc(FCount);
  FLast := X;
end;

class function TCounter<T>.Count: Integer;
begin
  Result := TCounter<T>.FCount;
end;

class function TCounter<T>.Last: T;
begin
  Result := FLast;
end;

class function TCounter<T>.Named: string;
begin
  Result := FName + '/' + IntToStr(Total);
end;

class procedure TPlain<T>.Touch;
begin
  Inc(FUsed);
end;

class function TPlain<T>.Used: Integer;
begin
  Result := FUsed;
end;

class function THolder<T>.Plain: Integer;
begin
  TPlain<T>.Touch;
  TPlain<T>.Touch;
  Result := TPlain<T>.Used;
end;

class function THolder<T>.Counted(const X: T): Integer;
begin
  TCounter<T>.Hit(X);
  Result := TCounter<T>.Count;
end;

procedure UnitUses;
begin
  TCounter<Byte>.Hit(7);
  TCounter<string>.Hit('unit');
  WriteLn('unit A ', TCounter<Byte>.Count, ' ', TCounter<string>.Count, ' ', TCounter<string>.Last, ' ', TCounter<string>.Named);
end;

initialization
  WriteLn('A initialization');
finalization
  WriteLn('A finalization');
end.
