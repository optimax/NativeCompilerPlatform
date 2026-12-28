unit GenericStartsUse;
{ GenericStartOrder's unit that names instances (TO-DO-PAS "Native Pascal: Generic Types' Instances Started in dcc64's
  Order"): in its interface's type declaration, in its implementation's routines in the order declared, one never called
  whose instance the program names, and in its initialization section; dcc64 starts them with this unit, in that order. }

interface

uses
  GenericStartsGen;

type
  TUseAlias = TR<T13>;

procedure UseIt;

implementation

procedure Early;
begin
  TC<T14>.Hello;
end;

procedure UseIt;
begin
  TR<T15>.Hello;
  Early;
  TUseAlias.Hello;
end;

procedure NotCalled;
begin
  TR<T21>.Hello;
end;

initialization
  WriteLn('GenericStartsUse init');
  TR<T16>.Hello;

finalization
  WriteLn('GenericStartsUse final');

end.
