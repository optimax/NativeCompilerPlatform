unit GenericClassStaticsB;
{ GenericClassTemplateStatics' second unit: it names TCounter<Word>, TCounter<Integer> and THolder<Word>, which its
  initialization starts, the program naming TCounter<Integer> after it. }

interface

procedure UnitBUses;

implementation

uses
  GenericClassStaticsA;

procedure UnitBUses;
begin
  TCounter<Word>.Hit(9);
  TCounter<Integer>.Hit(-1);
  WriteLn('unit B ', TCounter<Word>.Count, ' ', TCounter<Integer>.Count, ' ', THolder<Word>.Plain, ' ', TCounter<Word>.Last);
end;

initialization
  WriteLn('B initialization');
finalization
  WriteLn('B finalization');
end.
