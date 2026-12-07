/** @type {import('tailwindcss').Config} */
module.exports = {
  content: [
    "./Views/**/*.cshtml",
    "./wwwroot/js/**/*.js",
  ],
  theme: {
    extend: {
      fontFamily: {
        sans: ['"IBM Plex Sans Arabic"', 'sans-serif'],
      },
      colors: {
        medora: {
          deep: '#0a2a2e',
          darker: '#071e21',
          mid: '#144d52',
          emerald: '#1d6465',
          glow: '#3f9688',
          lime: '#c8f169',
          limeHover: '#d5f682',
          surface: '#f4f8f7',
          ink: '#0c292d',
          muted: '#587276',
        },
      },
    },
  },
  plugins: [],
};
