program NilForTypeParameters;

{$APPTYPE CONSOLE}

{ nil given to a value of a type parameter that takes no nil, unconstrained or of the record constraint, is E2010 'T' and
  'Pointer', as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2010 for nil Given to a Result of an Unconstrained Type
  Parameter", its probes), each on dcc64's line: a function's Result, a local, a field, a method's parameter, a record's
  method's and a class function's Result. A type parameter of the class, constructor, class's or interface's constraint
  takes it; Default(T) is no nil. }

type
  IFoo = interface end;
  TBase = class end;
  TBox<T> = class
    F: T;
    function Get: T;
    procedure Put(X: T);
    procedure Test;
  end;
  TCls<T: class> = class
    F: T;
    function Get: T;
    procedure Put(X: T);
    procedure Test;
  end;
  TRecC<T: record> = class
    function Get: T;
    procedure Test;
  end;
  TCtor<T: constructor> = class
    function Get: T;
  end;
  TIntf<T: IFoo> = class
    function Get: T;
    procedure Test;
  end;
  TBaseC<T: TBase> = class
    procedure Test;
  end;
  TCC<T: class, constructor> = class
    procedure Test;
  end;
  TRec2<T: record> = record
    F: T;
    function Get: T;
  end;
  TG<T> = record
    class function Make: T; static;
  end;

function TBox<T>.Get: T;
begin
  Result := nil;
end;

procedure TBox<T>.Put(X: T); begin end;

procedure TBox<T>.Test;
var
  L: T;
begin
  L := nil;
  F := nil;
  Put(nil);
  L := Default(T);
  Put(Default(T));
end;

function TCls<T>.Get: T;
begin
  Result := nil;
end;

procedure TCls<T>.Put(X: T); begin end;

procedure TCls<T>.Test;
var
  L: T;
begin
  L := nil;
  F := nil;
  Put(nil);
  if L = nil then;
end;

function TRecC<T>.Get: T;
begin
  Result := nil;
end;

procedure TRecC<T>.Test;
var
  L: T;
begin
  L := nil;
end;

function TCtor<T>.Get: T;
begin
  Result := nil;
end;

function TIntf<T>.Get: T;
begin
  Result := nil;
end;

procedure TIntf<T>.Test;
var
  L: T;
begin
  L := nil;
end;

procedure TBaseC<T>.Test;
var
  L: T;
begin
  L := nil;
end;

procedure TCC<T>.Test;
var
  L: T;
begin
  L := nil;
end;

function TRec2<T>.Get: T;
begin
  Result := nil;
end;

class function TG<T>.Make: T;
begin
  Result := nil;
end;

begin
end.
