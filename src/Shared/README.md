# Shared source

These files are compiled into every library that needs them, instead of being public API or
relying on `InternalsVisibleTo` between packages that can be updated separately.
