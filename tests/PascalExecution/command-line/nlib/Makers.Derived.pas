unit Makers.Derived;
{ The constructors a class inherits, which npas --show-nlib lists after the class's own, each the declaring class's function
  with a maker of the class (the across draft's section 7.11, item 1), as Pascal's member lookup finds them on the class from
  another unit: TOverloaded's Create declared overload beside TBase's two, TReintroduced's declared reintroduce alone, TSized's
  override of the virtual CreateSized, which TDeeper inherits in place of TBase's; never TBase's private CreateHidden, nor
  TObject's Create, whose signature TBase's has. UsesMakers.dpr makes each class through them from the .nlib. TProtected's
  protected Create, which is not overload, and TStrictHidden's strict protected one, declared reintroduce, hide TBase's public
  ones from a descendant's code but not from another unit's, where dcc64 makes a TProtected through TBase's Create and
  Create(Name): their declarations list TBase's, and TProtectedChild's TProtected's protected Create too, which a descendant
  reaches (TO-DO-PAS "Native Pascal: A Protected Constructor Hiding an Ancestor's Public One in a Class's Declarations"). }

interface

uses
  Makers.Base;

type
  TOverloaded = class(TBase)
  public
    constructor Create(Count: Integer); overload;
  end;

  TReintroduced = class(TBase)
  public
    constructor Create(Flag: Boolean); reintroduce;
  end;

  TSized = class(TBase)
  public
    constructor CreateSized(Size: Integer); override;
  end;

  TDeeper = class(TSized)
  end;

  TProtected = class(TBase)
  protected
    constructor Create(Flag: Boolean);
  end;

  TProtectedChild = class(TProtected)
  end;

  TStrictHidden = class(TBase)
  strict protected
    constructor Create(Flag: Boolean); reintroduce;
  end;

  IMade = interface
    ['{7C0D2E11-5A3B-4C6D-8E9F-A0B1C2D3E4F5}']
    function Made: string;
  end;

implementation

constructor TOverloaded.Create(Count: Integer);
begin
  Made := 'TOverloaded.Create';
end;

constructor TReintroduced.Create(Flag: Boolean);
begin
  Made := 'TReintroduced.Create';
end;

constructor TSized.CreateSized(Size: Integer);
begin
  inherited CreateSized(Size);
  Made := Made + ', TSized.CreateSized';
end;

constructor TProtected.Create(Flag: Boolean);
begin
  Made := 'TProtected.Create';
end;

constructor TStrictHidden.Create(Flag: Boolean);
begin
  Made := 'TStrictHidden.Create';
end;

end.
