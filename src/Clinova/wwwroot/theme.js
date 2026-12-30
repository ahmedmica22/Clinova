// Remembers the light or dark choice for a year. ThemePreference.cs reads it on the next load.
window.clinovaTheme = {
    save: dark => document.cookie =
        `clinova-theme=${dark ? "dark" : "light"}; path=/; max-age=31536000; samesite=lax`,
    // The public pages are not interactive, so the server renders them again with the new choice.
    toggle: () => {
        window.clinovaTheme.save(!document.cookie.includes("clinova-theme=dark"));
        location.reload();
    }
};
