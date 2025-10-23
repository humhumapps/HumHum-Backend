/// <binding ProjectOpened='watch' />
var gulp = require("gulp");
var sass = require("gulp-sass")(require("node-sass"));
var cssimport = require("gulp-cssimport");
var rtlcss = require('gulp-rtlcss');
var sassVariables = require('gulp-sass-variables');

//var debug = require('gulp-debug');
var rename = require("gulp-rename");
var changeCase = require("lower-case");

gulp.task("css-ltr", function () {
    return gulp.src('Styles/**/*.scss', { base: 'Styles', since: gulp.lastRun("css") })
        .pipe(sassVariables({
            $isRtl: false
        }))
        .pipe(sass({ includePaths: './node_modules/', outputStyle: 'compressed' }))
        .pipe(cssimport({}))
        .pipe(rename(function (path) {
            path.dirname = changeCase.lowerCase(path.dirname);
            path.basename = changeCase.lowerCase(path.basename);
            path.extname = changeCase.lowerCase(path.extname);
        }))
        .pipe(gulp.dest('wwwroot/css'));
});

gulp.task("css-rtl", function () {
    return gulp.src('Styles/**/*.scss', { base: 'Styles', since: gulp.lastRun("css") })
        .pipe(sassVariables({
            $isRtl: true
        }))
        .pipe(sass({ includePaths: './node_modules/', outputStyle: 'compressed' }))
        .pipe(cssimport({}))
        .pipe(rename(function (path) {
            path.dirname = changeCase.lowerCase(path.dirname);
            path.basename = changeCase.lowerCase(path.basename);
            path.extname = changeCase.lowerCase(path.extname);
        }))
        .pipe(rtlcss())
        .pipe(gulp.dest('wwwroot/css-rtl'));
});

gulp.task("css", gulp.series('css-ltr', 'css-rtl'));

gulp.task("js", function () {
    return gulp.src('Scripts/**/*.js', { base: 'Scripts', since: gulp.lastRun("js") })
        .pipe(rename(function (path) {
            path.dirname = changeCase.lowerCase(path.dirname);
            path.basename = changeCase.lowerCase(path.basename);
            path.extname = changeCase.lowerCase(path.extname);
        }))
        .pipe(gulp.dest('wwwroot/js'));
});

gulp.task('watch', function () {
    gulp.watch('./Styles/**/**.scss', gulp.series('css'));
    gulp.watch('./Scripts/**/**.js', gulp.series('js'));
});

gulp.task('default', gulp.series('css', 'js', gulp.parallel('watch')));