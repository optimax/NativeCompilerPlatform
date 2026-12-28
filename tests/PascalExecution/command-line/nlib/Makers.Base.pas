unit Makers.Base;
{ The constructors Makers.Derived's classes inherit, which its .nlib's declarations name with makers of those classes (the
  across draft's section 7.11, item 1): two of one name declared overload, a virtual one, and a private one, which no class of
  another unit inherits. Each says which ran. }

interface

type
  TBase = class
  private
    constructor CreateHidden(Seed: Integer);
  public
    Made: string;
    constructor Create; overload;
    constructor Create(const Name: string); overload;
    constructor CreateSized(Size: Integer); virtual;
  end;

implementation

constructor TBase.CreateHidden(Seed: Integer);
begin
  Made := 'TBase.CreateHidden';
end;

constructor TBase.Create;
begin
  Made := 'TBase.Create';
end;

constructor TBase.Create(const Name: string);
begin
  Made := 'TBase.Create(' + Name + ')';
end;

constructor TBase.CreateSized(Size: Integer);
begin
  Made := 'TBase.CreateSized';
end;

end.
