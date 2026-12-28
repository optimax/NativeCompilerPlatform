unit ClassConstructorsB;
{ ClassConstructors' second unit: TFirstChild, which nothing uses, whose class constructor never runs; ShowWordSize names
  TSized<Word> first, so its class constructor runs before this unit's initialization section, its class destructor after
  this unit's finalization section. }

interface

uses
  ClassConstructorsA;

type
  TFirstChild = class(TFirst)
    class constructor Create;
    class destructor Destroy;
  end;

procedure ShowWordSize;

implementation

class constructor TFirstChild.Create;
begin
  WriteLn('TFirstChild''s class constructor, Count ', TFirst.Count);
end;

class destructor TFirstChild.Destroy;
begin
  WriteLn('TFirstChild''s class destructor');
end;

procedure ShowWordSize;
begin
  WriteLn('ShowWordSize ', TSized<Word>.Size);
end;

initialization
  WriteLn('ClassConstructorsB initialized');
finalization
  WriteLn('ClassConstructorsB finalized');
end.
