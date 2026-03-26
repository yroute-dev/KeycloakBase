/** @type {import('tailwindcss').Config} */
module.exports = {
  // Pfade zu allen Dateien die Tailwind-Klassen enthalten
  content: [
    // Blazor Web Projekt
    "./**/*.{razor,html,cshtml}",
    // Shared Projekt (wichtig für gemeinsame Komponenten!)
    "../KeycloakTest.Shared/**/*.{razor,html,cshtml}",
  ],
  theme: {
    extend: {
      // Eigene Farben für das Projekt
      colors: {
        // Dunkles Theme basierend auf gray-900
        primary: {
          50: '#faf5ff',
          100: '#f3e8ff',
          200: '#e9d5ff',
          300: '#d8b4fe',
          400: '#c084fc',
          500: '#a855f7', // Haupt-Lila
          600: '#9333ea',
          700: '#7c3aed',
          800: '#6b21a8',
          900: '#581c87',
        },
      },
      // Animationen
      animation: {
        'spin-slow': 'spin 2s linear infinite',
      },
    },
  },
  plugins: [
    // Hier können Tailwind-Plugins hinzugefügt werden
    // z.B. @tailwindcss/forms, @tailwindcss/typography
  ],
}
