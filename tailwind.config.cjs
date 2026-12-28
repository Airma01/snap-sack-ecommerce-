/** @type {import('tailwindcss').Config} */
module.exports = {
  content: [
    './Views/**/*.cshtml',
    './Areas/**/*.cshtml',
    './wwwroot/js/**/*.js',
    './Controllers/**/*.cs',
    './ViewModels/**/*.cs'
  ],
  theme: {
    extend: {
      colors: {
        ink: '#14231e',
        moss: '#345c48',
        leaf: '#75a47c',
        cream: '#f7f7f1',
        sand: '#ececdf',
        orange: '#d77745'
      },
      boxShadow: {
        soft: '0 24px 80px rgba(24, 43, 34, .12)'
      },
      fontFamily: {
        sans: ['Inter', 'ui-sans-serif', 'system-ui', 'sans-serif']
      }
    }
  },
  plugins: []
};
