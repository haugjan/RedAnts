namespace RedAnts.Show.Agent.Tests;

// Die Vorlagen liegen in einem Ordner, den sich alle teilen, und sein Inhalt geht in den
// Schlüssel jedes Clips ein. Schreibt eine Prüfung dort hinein, während eine andere liest,
// wechselt der Schlüssel mitten im Lauf. Darum laufen diese Klassen nacheinander.
[CollectionDefinition(Name)]
public sealed class AnimationFolder
{
    public const string Name = "Vorlagenordner";
}
